using System.Numerics;

namespace RaidFight.Sim;

/// <summary>How raiders think: notice danger, weigh greed against safety, follow orders, do their job.</summary>
public sealed partial class Fight
{
    private const float Margin = 0.45f, // how far from an edge people like to be
        Clear = 0.5f; // and how far they go: a little further, or they would flee from where they just went

    private void StepRaider(Raider r)
    {
        if (_practice && r.Index > 0) return; // friends only stand there and suffer
        r.Stress = MathF.Max(0f, r.Stress - 0.06f * Dt);
        // Damage casters conserve a small reserve for their rotation.
        float reserve = r.Class.Resource == Resource.Mana && r.Def.Role != Role.Healer && r.Fuel < 5f ? 3f : 0f;
        r.Fuel = MathF.Min(ClassDef.FullFuel, r.Fuel + (r.ComesBack + reserve) * r.RefuelMod * Dt);
        if (r.Class.ChargeEvery > 0f)
        {
            if (r.Charges >= r.MostCharges) r.NextChargeAt = Time + r.Class.ChargeEvery;
            else if (Time >= r.NextChargeAt) (r.Charges, r.NextChargeAt) = (r.Charges + 1, Time + r.Class.ChargeEvery);
        }
        if (r.Moving) r.StillSince = Time;
        if (Time < r.KnockedUntil + Dt * 0.5f)
        {
            r.Moving = r.Astray = true;
            r.Pos = ClampToArena(r.Pos + r.KnockVelocity * Dt);
            return;
        }

        if (IsLockedUp(r)) { r.Moving = false; return; }
        StepCast(r);
        if (_practice && !_rotates) { StepPerformer(r); return; }
        StepSpecial(r);
        SaveThemselves(r);
        NoticeZones(r);
        if (IsDragged(r)) { r.Astray = true; return; }
        if (WalkTheCircle(r) || AvoidDanger(r) || FollowOrder(r) || DoDuty(r) || HoldFormation(r) || LookForTheHurt(r))
        {
            r.Astray = true;
            if (r.Moving && Time >= r.NextActionAt) PressKit(r, PickEnemy(r), onTheRun: true);
            return;
        }

        if (r.Casting is not null)
        {
            r.Moving = false; // arrived with a spell that they began on the run
            return;
        }
        if (StepRaising(r)) return;
        AutoInterrupt(r);
        AutoDispel(r);
        if (r.Role == Role.Tank) MindThreat(r);
        DoJob(r);
    }

    // ---- danger ---------------------------------------------------------------------------

    /// <summary>The boss's current tank is meant to stand in cones.</summary>
    private bool IsTheirJob(Raider r, Hazard h) =>
        h.Shape == HazardShape.Cone && r.Role == Role.Tank && Boss.Target == r;

    /// <summary>Around 1: some see it at once, a few far too late. Nobody moves in step.</summary>
    private float Spread() => 0.35f + 1.95f * Roll() * (0.35f + 0.65f * Roll());

    /// <summary>Everyone gets a fresh reaction roll: awareness helps, stress and low spirits hurt, nobody is perfect.</summary>
    private float Reaction(Raider r) =>
        (Habits.NoticesAfter(r.Def.Personality) * Habits.GetsGoing(r.Def.Personality) * Spread() + r.Stress * 0.5f + MathF.Max(0f, 0.5f - r.Morale) * 0.6f)
        * (1f + Temper.SlowerBy * Hot(Loudest)) * (Time < r.CarefulUntil ? 0.6f : 1f); // and nobody thinks well while being shouted at

    private void NoticeZones(Raider r)
    {
        foreach (Hazard h in Hazards)
        {
            ref float notices = ref h.NoticedAt[r.Index];
            if (h.Aims == r)
            {
                if (notices < 0f) notices = Time + Reaction(r) * (1f - 0.45f * Prepared(r, CallKind.Dodge));
                else if (Time >= notices && Time - Dt < notices && Time >= r.FormationUntil) Lure(r, h);
            }
            else if (h.Soak || h.Follow == r) // calls for doing something rather than fleeing
            {
                if (h.Impacted || h.Rotating) continue;
                // Seeing a circle is quick. Working out that it is yours takes longer.
                if (notices < 0f) notices = Time + Reaction(r) * (h.Spread ? 1.6f : 1f) * (1f - 0.45f * Prepared(r, h.Soak ? CallKind.Gather : CallKind.Dodge));
                else if (h.Spread && Time < r.TangledUntil) notices = MathF.Max(notices, r.TangledUntil + Dt);
                else if (Time >= notices && Time - Dt < notices) TakeDuty(r, h);
            }
            else if (notices < 0f && Fears(r, h) && h.Threatens(r.Pos, Margin))
            {
                notices = Time + Reaction(r) * (1f - 0.45f * Prepared(r, CallKind.Dodge));
                Regret(r, CallKind.Dodge);
                if (h.Dazzles) GuessTheWay(r, h);
            }
        }
    }

    private bool Fears(Raider r, Hazard h) =>
        !h.Soak && h.Follow != r && h.Aims != r && !IsTheirJob(r, h) && !(h.Rock && h.Impacted)
        && (!h.Spread || (h.ImpactAt - Time < 1.6f && Time >= r.TangledUntil)); // give the marked one a chance to leave first

    /// <summary>True while the raider is busy getting out of something.</summary>
    private bool AvoidDanger(Raider r)
    {
        if (Stubborn(r)) { r.Escape = null; return false; }
        if (r.Escape is null)
        {
            Hazard? threat = null;
            float soonest = float.MaxValue;
            foreach (Hazard h in Hazards)
            {
                float notices = h.NoticedAt[r.Index];
                if (notices < 0f || Time < notices || !Fears(r, h) || !h.Threatens(r.Pos, Margin)) continue;
                float arrives = h.ArrivesAt(r.Pos, Time);
                if (arrives < soonest) (threat, soonest) = (h, arrives);
            }
            if (threat is null || Time < r.NextEscapeAt || WantsToFinishCast(r, threat, soonest)) return false;

            r.NextEscapeAt = Time + 0.25f;
            Vector2 spot = Overshoot(r, PickEscape(r));
            if (spot == r.Pos) return false; // nowhere better: carry on and hope
            r.Escape = spot;
            r.OrderedSpot = null;
            if (LeapOut(r, spot)) return true;
            if (r.Stress > 0.45f && r.Def.Personality.Composure < 0.5f) Say(r, Moment.Panic);
            else if (Roll() < 0.2f) Say(r, Moment.Dodge);
        }

        if (!RunTo(r, r.Escape!.Value, SpeedOf(r))) return true;
        r.Escape = null;
        return false;
    }

    /// <summary>Those who can jump do, unless the way out is only a step.</summary>
    private bool LeapOut(Raider r, Vector2 spot)
    {
        if (Vector2.DistanceSquared(r.Pos, spot) < 4f || Time < r.KnockedUntil) return false;
        for (int i = 0; i < r.Kit.Count; i++)
        {
            if (r.Kit[i].Leap != Leap.Away || Time < r.KitReadyAt[i]) continue;
            Vector2 far = ClampToArena(r.Pos + Vector2.Normalize(spot - r.Pos) * 8f);
            float score = 0f;
            r.Escape = IsClear(r, far, ref score) && score == 0f ? far : spot;
            CancelCast(r);
            CastSpell(r, i, r);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Going somewhere without being in danger. All but the oblivious walk around what burns, or wait for it to end.
    /// True once there, or once this is as close as it gets.
    /// </summary>
    private bool Walk(Raider r, Vector2 spot, float tolerance, bool insist = false)
    {
        if (r.Def.Personality.Awareness <= 0.3f || Vector2.DistanceSquared(r.Pos, spot) <= tolerance * tolerance) return RunTo(r, spot, SpeedOf(r), tolerance);
        if (_rocks.Count > 0) spot = BesideRocks(spot, r.Pos);
        // Circles are in the way like rocks. Of other shapes they only see that the next step would burn.
        _obstacles.Clear();
        foreach (Hazard rock in _rocks) _obstacles.Add((rock.Center, RockSize));
        foreach (Hazard h in Hazards) if (h.Shape == HazardShape.Circle && Burns(r, h) && !h.Contains(r.Pos)) _obstacles.Add((h.Center, h.Radius + Clear));
        Vector2 step = spot;
        if (_obstacles.Count > 0)
        {
            if (NextStep(r.Pos, spot) is Vector2 next) step = next;
            else if (!insist)
            {
                r.Moving = false;
                return true;
            }
        }
        Vector2 way = step - r.Pos;
        float dist = way.Length();
        if (dist > 0.01f && !insist && r.Duty is null && RanFrom(r, r.Pos + way * MathF.Min(1f, 0.7f / dist)))
        {
            r.Moving = false;
            return true;
        }
        if (dist > 0.01f && Burning(r, r.Pos + way * MathF.Min(1f, 1.2f / dist)) is { Shape: not HazardShape.Circle })
        {
            way *= 1.2f / dist;
            bool chosen = Time < r.DetourUntil;
            float side = chosen ? r.DetourSide : r.Index % 2 == 0 ? 1f : -1f;
            foreach (float turn in Detours)
            {
                if (chosen && turn < 0f) continue; // it was the other way a moment ago: between two fires they would run to and fro
                Vector2 around = r.Pos + Geometry.Rotate(way, turn * side);
                if (Burning(r, around) is not null) continue;
                (r.DetourSide, r.DetourUntil) = (MathF.Sign(turn) * side, Time + 0.8f);
                RunTo(r, around, SpeedOf(r), 0.01f);
                return false;
            }
            if (chosen || !insist)
            {
                r.Moving = false;
                return !insist; // with an order they only wait
            }
        }
        if (step == spot) return RunTo(r, spot, SpeedOf(r), tolerance);
        MoveToward(r, step, SpeedOf(r), 0.001f);
        return false;
    }

    private static readonly float[] Detours = [0.7f, -0.7f, 1.4f, -1.4f];

    /// <summary>Nobody goes back into what they have just run out of. They wait at its edge until it is over.</summary>
    private bool RanFrom(Raider r, Vector2 spot)
    {
        if (Stubborn(r)) return false;
        foreach (Hazard h in Hazards)
        {
            float noticed = h.NoticedAt[r.Index];
            if (noticed >= 0f && Time >= noticed && Fears(r, h) && h.Threatens(spot, Margin) && !h.Threatens(r.Pos, Margin)) return true;
        }
        return false;
    }

    private bool Burns(Raider r, Hazard h) => Fears(r, h) && (h.Impacted || h.ImpactAt - Time < 0.6f);

    private Hazard? Burning(Raider r, Vector2 spot)
    {
        foreach (Hazard h in Hazards)
        {
            if (Burns(r, h) && h.Contains(spot, 0.3f) && !h.Contains(r.Pos, 0.3f)) return h;
        }
        return null;
    }

    private float SpeedOf(Raider r) => RunSpeed * Habits.Pace(r.Def.Personality) * r.SpeedMod * r.Gains.Speed * (r.Has(Quirk.Fleet) ? 1.2f : r.Has(Quirk.Swift) ? 1.15f : 1f);

    private bool WantsToFinishCast(Raider r, Hazard threat, float arrives)
    {
        if (r.Casting is null || (threat.Impacted && arrives <= Time)) return false;
        // Greedy raiders shave their safety margin, and the greediest gamble on a negative one.
        float greed = MathF.Min(1f, r.Def.Personality.Greed + (r.Racing ? 0.25f : 0f));
        float timeNeeded = threat.WayOut(r.Pos) / SpeedOf(r);
        float margin = 0.7f - greed * (1f - 0.4f * Prepared(r, CallKind.Dodge)); // told to move, even the greedy think twice
        margin = MathF.Max(MathF.Min(margin, 0.1f), margin - Habits.LeavesLater(r.Def.Personality));
        bool greedy = r.CastEndsAt + timeNeeded + margin < arrives;
        if (greedy && greed > 0.7f && Roll() < 0.02f) Say(r, Moment.Greedy);
        return greedy;
    }

    private Vector2 PickEscape(Raider r)
    {
        // Composed raiders find the short, useful way out. Panicking ones misjudge it.
        float panic = r.Stress * (1f - r.Def.Personality.Composure);
        float preferred = r.UpClose ? Boss.Reach : 14f;
        Vector2 best = r.Pos;
        float bestScore = float.MaxValue;
        for (int ring = 1; ring <= 6; ring++)
        {
            // The spots of a ring cannot beat a good one found closer in.
            if (bestScore < ring * 1.8f) break;
            for (int i = 0; i < 16; i++)
            {
                Vector2 spot = ClampToArena(r.Pos + Around[i] * (ring * 1.8f));
                float score = Vector2.Distance(spot, r.Pos)
                    + 0.35f * MathF.Max(0f, Vector2.Distance(spot, Boss.Pos) - preferred)
                    + Roll() * (0.6f + 9f * panic);
                if (score >= bestScore || !IsClear(r, spot, ref score) || score >= bestScore) continue;
                score += 1.5f * Crowding(r, spot, 1.5f);
                if (score < bestScore) (best, bestScore) = (spot, score);
            }
        }
        return best;
    }

    /// <summary>Bad feet carry them further than they had to go, if there is room.</summary>
    private Vector2 Overshoot(Raider r, Vector2 spot)
    {
        float more = Habits.RunsTooFar(r.Def.Personality), score = 0f;
        if (more <= 0f || spot == r.Pos) return spot;
        Vector2 further = ClampToArena(spot + Vector2.Normalize(spot - r.Pos) * more * 2f * r.Dice.NextSingle());
        return IsClear(r, further, ref score) && score == 0f ? further : spot;
    }

    private static readonly Vector2[] Around = MakeCompass();

    private static Vector2[] MakeCompass()
    {
        var ways = new Vector2[16];
        for (int i = 0; i < ways.Length; i++) ways[i] = Geometry.Rotate(new Vector2(0, 1), i * MathF.Tau / ways.Length);
        return ways;
    }

    private bool IsClear(Raider r, Vector2 spot, ref float score)
    {
        foreach (Hazard h in Hazards)
        {
            if (!Fears(r, h)) continue;
            if (h.Threatens(spot, Clear)) return false;
            if (h.Separates(r.Pos, spot)) score += 7f; // through the beam only if there is no other way
        }
        return true;
    }

    private int Crowding(Raider r, Vector2 spot, float room)
    {
        int n = 0;
        foreach (Raider o in Raiders)
        {
            if (o != r && o.Alive && Vector2.DistanceSquared(o.Escape ?? o.Pos, spot) < room * room) n++;
        }
        return n;
    }

    private bool SpotIsDangerous(Raider r, Vector2 spot)
    {
        foreach (Hazard h in Hazards)
        {
            if (!Fears(r, h)) continue;
            float notices = h.NoticedAt[r.Index];
            if ((notices < 0f ? h.SpawnedAt + 0.6f : notices) > Time) continue;
            if (h.Threatens(spot, Clear) || h.Separates(r.Pos, spot)) return true;
        }
        return false;
    }

    // ---- duties: soaks and marks ----------------------------------------------------------

    /// <summary>Called once, when the raider notices a soak or a mark on themselves.</summary>
    private void TakeDuty(Raider r, Hazard h)
    {
        if (Time < r.FormationUntil || r.OrderedSpot is not null) return; // already doing what the leader said
        Personality p = r.Def.Personality;
        if (h.Spread)
        {
            r.Duty = h;
            r.DutySpot = PickLonelySpot(r, h.Radius);
            if (Roll() < 0.6f) Say(r, Moment.Marked);
            return;
        }
        if (h.SoulOf == r) return; // nobody catches their own
        if (h.Cover) { SeekCover(r, h); return; }
        if (h.Follow == r || HasToHold(r)) return; // others come to the marked one, and somebody has to hold the boss

        float ready = Prepared(r, CallKind.Gather);
        if (h.Follow is not null)
        {
            // Everybody is wanted. The willing come, the distracted finish what they were doing.
            if (Roll() < 0.35f + 0.5f * p.Discipline + 0.15f * r.Morale + 0.4f * ready) StandIn(r, h);
            return;
        }
        int going = 0, able = 0;
        foreach (Raider o in Raiders)
        {
            if (!o.Alive || HasToHold(o)) continue;
            able++;
            if (o.Duty == h) going++;
        }
        if (going >= h.SoakNeeded) return;
        // In a crowd everybody assumes somebody else will go.
        float will = 0.35f + 0.6f * p.Discipline + 0.25f * r.Morale;
        float near = Vector2.DistanceSquared(r.Pos, h.Center) < 121f ? 1.3f : 0.6f;
        if (Roll() < will * near * (1f + ready) * h.SoakNeeded * 1.3f / able)
        {
            StandIn(r, h);
            if (Roll() < 0.7f) Say(r, Moment.Soaking);
        }
        else if (Roll() < 0.15f)
        {
            Say(r, Moment.NotMySoak);
            _refusedSoak = r;
        }
    }

    private void StandIn(Raider r, Hazard h)
    {
        r.Duty = h;
        r.DutySpot = Geometry.Spiral(r.Index % 24, h.Radius * 0.15f); // an offset: marks move
    }

    /// <summary>True while on the way. Once there they hold the spot and work from it.</summary>
    private bool DoDuty(Raider r)
    {
        if (r.Duty is not Hazard h) return false;
        if (h.Impacted || h.Follow is { Alive: false })
        {
            r.Duty = null;
            return false;
        }
        Vector2 spot = h.Soak ? ClampToArena(h.Center + r.DutySpot) : r.DutySpot;
        if (h.Soak && h.Contains(r.Pos, -0.4f) && !r.Moving) return false; // in a crowd people push each other. Nobody steps back for that
        if (SpotIsDangerous(r, spot)) return false;
        return !Walk(r, spot, 0.3f);
    }

    /// <summary>Somewhere a mark will hurt nobody else.</summary>
    private Vector2 PickLonelySpot(Raider r, float radius)
    {
        float panic = r.Stress * (1f - r.Def.Personality.Composure);
        Vector2 best = r.Pos;
        float bestScore = float.MaxValue;
        for (int ring = 0; ring <= 6; ring++)
        for (int i = 0; i < (ring == 0 ? 1 : 16); i++)
        {
            Vector2 spot = ClampToArena(r.Pos + Around[i] * (ring * 2.4f));
            float score = Vector2.Distance(spot, r.Pos) + Roll() * (0.5f + 8f * panic);
            if (score >= bestScore || !IsClear(r, spot, ref score)) continue;
            foreach (Raider o in Raiders)
            {
                if (o == r || !o.Alive) continue;
                Vector2 there = o.Duty is { Spread: true } ? o.DutySpot : o.Pos;
                if (Vector2.DistanceSquared(there, spot) < (radius + 0.5f) * (radius + 0.5f)) score += 4f;
            }
            if (score < bestScore) (best, bestScore) = (spot, score);
        }
        return best;
    }

    // ---- saving themselves and kicking ----------------------------------------------------

    private void SaveThemselves(Raider r)
    {
        // Careful raiders press their defensive early. Others forget until it is nearly too late.
        Personality p = r.Def.Personality;
        if (r.Potions > 0 && r.HpFraction < 0.35f && Time >= r.DefensiveUntil)
        {
            r.Potions--;
            Heal(r, r.MaxHp * 0.3f, r, "Healing Potion", School.Nature);
        }
        if (r.HpFraction < 0.2f + 0.2f * p.Awareness && TryDefensive(r)) Say(r, Moment.Defensive);
        else if (Boss.Casting is { Danger: Danger.TankHit } && Boss.CastTarget == r && Boss.CastEndsAt - Time < 1.2f
            && Roll() < p.Awareness * 0.018f && TryDefensive(r)) Say(r, Moment.Defensive);
    }

    private bool TryDefensive(Raider r)
    {
        float lasts = r.Class.DefenceLasts;
        if (Time < r.DefensiveReadyAt) return false;
        r.DefensiveReadyAt = Time + (r.Has(Quirk.QuickDefense) ? 22f : 45f);
        GiveDefensive(r, lasts);
        if (r.Has(Quirk.HealingDefense)) Heal(r, r.MaxHp * 0.35f, r, "Second Wind", School.Nature);
        return true;
    }

    private void GiveDefensive(Raider r, float lasts)
    {
        r.DefensiveUntil = MathF.Max(r.DefensiveUntil, Time + lasts);
        Emit(EventKind.Defensive, r.Id, duration: lasts);
    }

    private void AutoInterrupt(Raider r)
    {
        if (r.Role == Role.Healer || Time < r.InterruptReadyAt) return;
        bool keen = r.Has(Quirk.QuickKick); // they were waiting for it
        float ready = 0f;
        foreach (Enemy e in Enemies)
        {
            if (!e.Alive || !e.CanStop || Time - e.CastStartedAt < (keen ? 1.2f : 1.8f) - 0.5f * (ready = Prepared(r, CallKind.Kick))) continue;
            // On their own they only sometimes catch it, and late. In a crowd everybody waits for somebody else.
            if (Roll() < r.Def.Personality.Awareness * (keen ? 0.15f : 0.048f) * (1f + 2f * ready) / _kickers && TryInterrupt(r)) Say(r, Moment.Kicked);
            return;
        }
    }

    private const float DispelEvery = 8f;

    /// <summary>Takes one harmful thing off somebody, all of its stacks: off whoever was named, or whoever carries the most.</summary>
    private bool TryDispel(Raider r, Raider? wanted = null)
    {
        if (r.Role != Role.Healer || Time < r.DispelReadyAt || Time < r.KnockedUntil) return false;
        Raider? best = null;
        int most = 0;
        foreach (Raider o in Raiders)
        {
            if (!o.Alive || (wanted is not null && o != wanted) || !CanHeal(r, o)) continue;
            foreach (Aura a in o.Auras) if (a.Def.Cleansable && a.Stacks > most) (best, most) = (o, a.Stacks);
        }
        if (best is null) return false;
        int i = best.Auras.FindIndex(a => a.Def.Cleansable && a.Stacks == most);
        string what = best.Auras[i].Id;
        r.DispelReadyAt = Time + DispelEvery;
        r.Dispels++;
        RemoveAura(best, i);
        RefreshMods(best);
        Emit(EventKind.Dispelled, r.Id, best.Id, what);
        return true;
    }

    /// <summary>By themselves healers get around to it sooner or later, mostly later.</summary>
    private void AutoDispel(Raider r)
    {
        if (r.Role != Role.Healer || Time < r.DispelReadyAt || Roll() > 0.007f * r.Def.Personality.Awareness) return;
        TryDispel(r);
    }

    private Raider? BestDispeller(Order order)
    {
        Raider? best = null, wanted = Find(order.TargetId) as Raider;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || r.Role != Role.Healer || Time < r.DispelReadyAt || (wanted is not null && !CanHeal(r, wanted))) continue;
            if (best is null || r.Def.Personality.Discipline > best.Def.Personality.Discipline) best = r;
        }
        return best;
    }

    private float InterruptReach(Raider r, Enemy e) =>
        r.Role == Role.Ranged || r.Has(Quirk.QuickKick) ? 27f : e.Reach + 2f;

    private bool CanInterrupt(Raider r, Enemy e) =>
        r.Alive && r.Role != Role.Healer && Time >= r.InterruptReadyAt && Time >= r.KnockedUntil
        && Vector2.DistanceSquared(r.Pos, e.Pos) <= InterruptReach(r, e) * InterruptReach(r, e);

    private bool TryInterrupt(Raider r, Enemy? wanted = null)
    {
        Enemy? target = wanted is { Alive: true, CanStop: true } ? wanted : null;
        if (target is null)
        {
            foreach (Enemy e in Enemies)
            {
                if (!e.Alive || !e.CanStop || !CanInterrupt(r, e)) continue;
                if (target is null || e.Id == r.FocusId) target = e;
            }
        }
        if (target is null || !CanInterrupt(r, target)) return false;
        r.InterruptReadyAt = Time + (r.Has(Quirk.QuickKick) ? 7f : 14f);
        r.Kicks++;
        string what = target.Casting!.Name;
        target.Casting = null;
        target.NextCastAt = Time + Breather;
        Emit(EventKind.Interrupted, r.Id, target.Id, what);
        r.Morale = MathF.Min(1f, r.Morale + 0.03f);
        PraiseTheKick(r);
        return true;
    }

    // ---- tanks ----------------------------------------------------------------------------

    private bool TryTaunt(Raider r, Enemy e)
    {
        if (r.Role != Role.Tank || Time < r.TauntReadyAt || !e.Alive || !e.Def.Minds) return false;
        if (Vector2.DistanceSquared(r.Pos, e.Pos) > 25f * 25f) return false;
        r.TauntReadyAt = Time + 8f;
        Grab(e, r);
        if (r.FocusId is not null && r.FocusId != e.Id) r.FocusId = null;
        Emit(EventKind.Taunt, r.Id, e.Id);
        return true;
    }

    /// <summary>Unasked, tanks pick up what runs loose, and relieve each other. Some are slower to see it than others.</summary>
    private void MindThreat(Raider r)
    {
        if (Time < r.TauntReadyAt) return;
        float alert = r.Def.Personality.Awareness;
        foreach (Enemy e in Enemies)
        {
            if (!e.Alive || e.Target == r || !e.Def.Minds || e.Def.Twin || e.Target is null) continue;
            float chance;
            if (e.Target.Role != Role.Tank) chance = alert * (e.IsBoss ? Time < _huntUntil ? 0.006f * (1f + 8f * Prepared(r, CallKind.Brace)) : 0.08f : 0.02f * (1f + 8f * Prepared(r, CallKind.Adds)));
            else if (e.IsBoss && StacksOn(e.Target) >= StacksOn(r) + 3) chance = alert * r.Def.Personality.Discipline * 0.02f;
            else continue;
            if (Roll() < chance && TryTaunt(r, e))
            {
                if (e.IsBoss) Say(r, Moment.Taunt);
                return;
            }
        }
    }

    /// <summary>How badly the boss has worn this tank down.</summary>
    private static int StacksOn(Raider tank)
    {
        int most = 0;
        foreach (Aura a in tank.Auras)
        {
            if (!a.Def.Harmful) continue;
            int counts = a.Def.MaxStacks > 1 ? a.Stacks : a.Def.DamageTaken >= 1.5f ? 3 : 0; // crushed is as good as worn down
            if (counts > most) most = counts;
        }
        return most;
    }

    // ---- the job --------------------------------------------------------------------------

    private void DoJob(Raider r)
    {
        Enemy target = PickEnemy(r);
        // Healers who have just found somebody heal from there first, before they look for a better place.
        bool settled = r.Duty is not null || r.CircleWay != 0f || Time < r.SearchUntil || Time < r.FormationUntil || Time < r.HoldUntil || Time < r.TangledUntil;
        if (settled) r.Astray = true;
        else if (TakePosition(r, target))
        {
            if (r.Moving && Time >= r.NextActionAt) PressKit(r, target, onTheRun: true);
            return;
        }
        if (r.Moving) r.NextActionAt = MathF.Max(r.NextActionAt, Time + Habits.FindsFeet(r.Def.Personality));
        r.Moving = false;
        if (Time < r.NextActionAt) return;
        Face(r, target.Pos);
        if (!PressKit(r, target, onTheRun: false)) r.NextActionAt = MathF.Max(r.NextActionAt, Time + 0.15f);
    }

    private Enemy PickEnemy(Raider r)
    {
        if (r.FocusId is not null)
        {
            if (Find(r.FocusId) is Enemy { Alive: true, Def.Twin: false } focus) return focus;
            r.FocusId = null;
        }
        if (Enemies.Count == 1) return Boss;

        bool tank = r.Role == Role.Tank;
        if (tank && Boss.Target == r) return Boss;
        if (!tank && !r.ChasingAdds && Time < r.MindsAddsAt)
        {
            // Even the oblivious notice an add that is hitting them.
            foreach (Enemy e in Enemies)
            {
                if (!e.IsBoss && e.Alive && e.Target == r && r.Role != Role.Healer && Vector2.DistanceSquared(e.Pos, r.Pos) < 16f) return e;
            }
            return Boss;
        }
        Enemy? nearest = null;
        float best = float.MaxValue;
        foreach (Enemy e in Enemies)
        {
            if (e.IsBoss || !e.Alive || e.Def.Twin) continue;
            float score = Vector2.DistanceSquared(e.Pos, r.Pos);
            if (tank && e.Target is { Role: Role.Tank } && e.Target != r) score += 1000f;
            if (score < best) (nearest, best) = (e, score);
        }
        if (nearest is not null) return nearest;
        r.ChasingAdds = false;
        r.MindsAddsAt = float.MaxValue;
        return Boss;
    }

    /// <summary>A new wave. The sharp and dutiful will turn to it by themselves, after a while.</summary>
    private void NoticeAdds()
    {
        foreach (Raider r in Raiders)
        {
            if (!r.Alive || r.Role is Role.Healer or Role.Tank || r.MindsAddsAt < float.MaxValue) continue;
            Personality p = r.Def.Personality;
            float ready = Prepared(r, CallKind.Adds), minds = p.Awareness * p.Discipline * 0.7f;
            if (Roll() < minds + (1f - minds) * ready) r.MindsAddsAt = Time + (3f + (1f - p.Awareness) * 5f) * (1f - 0.75f * ready);
        }
    }

    // ---- where to stand -------------------------------------------------------------------

    private int _tanks; // how many the raid brought

    /// <summary>Hands out places: melee around the boss's back, ranged and healers in rows to either side of its front.</summary>
    private void AssignPlaces()
    {
        int melee = 0, back = 0;
        foreach (Raider r in Raiders)
        {
            if (r.Role == Role.Tank) _tanks++;
            else if (r.UpClose) melee++;
            else back++;
        }
        Vector2[] rows = MakeRows(back);
        // Healers spread evenly through the rows so everybody has one near.
        int healers = 0;
        foreach (Raider r in Raiders) if (r.Role == Role.Healer && !r.UpClose) healers++;
        var taken = new bool[rows.Length];
        int nextHealer = 0, nextMelee = 0, nextTank = 0, nextRanged = 0;

        foreach (Raider r in Raiders)
        {
            if (r.Role != Role.Healer || r.UpClose) continue;
            int slot = (int)((nextHealer++ + 0.5f) * back / healers);
            while (taken[slot]) slot = (slot + 1) % back;
            taken[slot] = true;
            r.HomeOffset = r.HomeSlot = rows[slot];
        }
        foreach (Raider r in Raiders)
        {
            if (r.Role == Role.Ranged)
            {
                while (taken[nextRanged]) nextRanged++;
                r.HomeOffset = r.HomeSlot = rows[nextRanged++];
            }
            else if (r.UpClose && r.Role != Role.Tank)
            {
                PlaceMelee(r, nextMelee++, melee);
            }
            else if (r.Role == Role.Tank)
            {
                r.SlotAngle = (nextTank % 2 == 0 ? 1f : -1f) * (0.95f + 0.35f * (nextTank / 2));
                nextTank++;
            }
        }

        int front = 0;
        foreach (Raider r in Raiders)
        {
            r.NextStrafeAt = 3f + Roll() * 4f;
            r.Facing = new Vector2(0, -1);
            r.Pos = r.UpClose
                ? ClampToArena(Anchor + Geometry.Rotate(new Vector2(0, Boss.Reach + 4.5f), Fan(front++, 1.3f / (Boss.Reach + 4.5f))))
                : ClampToArena(Anchor + r.HomeSlot + Vector2.Normalize(r.HomeSlot) * 2f);
            r.FirstSlot = r.HomeSlot;
        }
    }

    /// <summary>0, 1, -1, 2, -2 ... times the step.</summary>
    private static float Fan(int i, float step) => (i % 2 == 0 ? -1 : 1) * ((i + 1) / 2) * step;

    private void PlaceMelee(Raider r, int index, int count)
    {
        // One tight arc behind the boss; when it is full, a second one just outside it.
        const float widest = 1.75f; // radians either side of its back
        float step = 1.35f / Boss.Reach;
        int perArc = Math.Max(1, (int)(2f * widest / step));
        int arc = index / perArc, inArc = Math.Min(perArc, count - arc * perArc);
        float spacing = count <= 3 ? 0.75f : step;
        r.SlotAngle = (index % perArc - (inArc - 1) * 0.5f) * spacing + (count == 1 ? 0.35f : 0f) + (arc % 2) * step * 0.5f;
        r.SlotDepth = arc * 1f;
    }

    /// <summary>Spots for ranged and healers, relative to the boss's anchor, centre outward and front row first.</summary>
    private Vector2[] MakeRows(int count)
    {
        var spots = new Vector2[count];
        if (count <= 4)
        {
            for (int i = 0; i < count; i++) spots[i] = Geometry.Rotate(new Vector2(0, 11f), (i - (count - 1) * 0.5f) * 0.75f);
            return spots;
        }
        // Leave the line behind the tank open: that is where cones go.
        const float gap = 0.42f, widest = 2.1f, room = 2.5f;
        float reach = ArenaRadius + Anchor.Y - 1.5f;
        int placed = 0;
        for (float radius = Boss.Reach + 5.8f; placed < count; radius = MathF.Min(reach, radius + room))
        {
            float step = room / radius;
            int perSide = Math.Max(1, (int)((widest - gap) / step) + 1);
            int here = Math.Min(perSide * 2, count - placed);
            for (int i = 0; i < here; i++) spots[placed++] = Geometry.Rotate(new Vector2(0, radius), (i % 2 == 0 ? 1f : -1f) * (gap + i / 2 * step));
        }
        return spots;
    }

    /// <summary>
    /// After a soak, a dodge, a push or an order nobody walks back across the room. Their place is now about where they are:
    /// close enough to do their work, and a little apart from the others, as much as each of them likes.
    /// </summary>
    private void SettleHere(Raider r, Enemy target)
    {
        r.Astray = false;
        if (r.UpClose)
        {
            if (target.Target == r) return;
            Vector2 back = BackOf(r, target);
            r.SlotAngle = FreeAngle(r, target, AngleBetween(back, Geometry.DirectionOr(r.Pos - target.Pos, back)), back);
            return;
        }
        float room = Habits.KeepsAway(r.Def.Personality);
        Vector2 apart = Vector2.Zero;
        foreach (Raider o in Raiders)
        {
            if (o == r || !o.Alive) continue;
            Vector2 d = r.Pos - o.Pos;
            float near = d.Length();
            if (near < room) apart += Geometry.DirectionOr(d, Around[r.Index * 7 % Around.Length]) * (room - near) * 0.6f;
        }
        if (apart.LengthSquared() > MostApart * MostApart) apart = Vector2.Normalize(apart) * MostApart;
        Vector2 spot = r.Pos + apart, fromBoss = spot - Boss.Pos;
        float far = fromBoss.Length(), wanted = Math.Clamp(far, Boss.Reach + 3f, r.Role == Role.Healer ? HealRange - 4f : ShotRange - 1f);
        if (far != wanted) spot = Boss.Pos + Geometry.DirectionOr(fromBoss, Boss.Facing) * wanted;
        r.HomeOffset = r.HomeSlot = ClampToArena(spot) - Anchor;
        r.NextStrafeAt = Time + 5f + Roll() * 6f;
    }

    private const float MostApart = 2.2f;

    /// <summary>How far from its back they stand at most: nobody but a tank goes in front of a boss.</summary>
    private static float WidestAt(Raider r, Enemy target) => target.IsBoss && r.Role != Role.Tank ? 2.1f : MathF.PI;

    /// <summary>The nearest place around it that is not in front of its mouth and not taken, and safe if asked for. Angles count from its back.</summary>
    private float FreeAngle(Raider r, Enemy target, float angle, Vector2 back, bool safe = false)
    {
        float widest = WidestAt(r, target);
        angle = Math.Clamp(angle, -widest, widest);
        float step = 1.2f / target.Reach;
        for (int i = 0; i < (safe ? 24 : 12); i++)
        {
            float next = angle + Fan(i, step);
            if (MathF.Abs(next) > widest) continue;
            bool taken = false;
            Vector2 spot = target.Pos + Geometry.Rotate(back, next) * (target.Reach - 0.4f + r.SlotDepth);
            foreach (Raider o in Raiders) if (o != r && o.Alive && o.UpClose && Vector2.DistanceSquared(o.Pos, spot) < 0.8f) taken = true;
            if (!taken && !(safe && SpotIsDangerous(r, spot))) return next;
        }
        return angle;
    }

    /// <summary>True while walking to where this raider wants to stand.</summary>
    private bool TakePosition(Raider r, Enemy target)
    {
        Vector2 spot;
        float slack;
        bool inReach = true;
        if (r.UpClose && !target.IsBoss) r.Astray = true; // and back to the boss by the shortest way
        else if (r.Astray) SettleHere(r, target);
        if (Drifts(r, target)) return true;
        if (r.UpClose)
        {
            float distance = target.Reach - 0.4f + r.SlotDepth;
            if (target.IsBoss && target.Target == r) spot = WhereToHoldTheBoss(target, distance);
            else if (target.IsBoss) spot = target.Pos + Geometry.Rotate(r.Role == Role.Tank ? target.Facing : -target.Facing, r.SlotAngle) * distance;
            else spot = target.Pos + Geometry.Rotate(Geometry.DirectionOr(Boss.Pos - target.Pos, target.Facing), r.SlotAngle) * distance;
            spot = ClampToArena(spot);
            slack = target.IsBoss && target.Target == r && _turned ? 0.5f : 1.6f;
            float reach = MeleeReach(target), tooClose = MathF.Max(0f, distance - 1.1f), distSq = Vector2.DistanceSquared(r.Pos, target.Pos);
            inReach = distSq <= reach * reach && distSq >= tooClose * tooClose;
            Vector2 side = r.Pos - target.Pos;
            if (inReach && !r.Moving && target.IsBoss && target.Target != r && MathF.Abs(AngleBetween(target.Facing, side)) > 0.9f)
            {
                r.SlotAngle = AngleBetween(r.Role == Role.Tank ? target.Facing : -target.Facing, side); // he turned, they need not
                return false;
            }
        }
        else
        {
            if (Time >= r.NextStrafeAt)
            {
                // Real players never stand perfectly still. They shuffle about their place between casts.
                Personality p = r.Def.Personality;
                r.NextStrafeAt = Time + (5f + Roll() * 6f) * Habits.StandsFactor(p);
                float sway = 0.6f + 1.6f * (1f - p.Composure) + Habits.ExtraSway(p);
                r.HomeOffset = r.HomeSlot + new Vector2(Roll() - 0.5f, Roll() - 0.5f) * sway;
            }
            spot = ClampToArena(Anchor + r.HomeOffset);
            slack = 0.8f;
            if (!target.IsBoss && Vector2.DistanceSquared(spot, target.Pos) > 23f * 23f)
            {
                spot = target.Pos + Geometry.DirectionOr(r.Pos - target.Pos, target.Facing) * 22f;
                r.Astray = true;
            }
            if (r.Role == Role.Ranged) spot = WhereToAimFrom(spot, target);
            spot = ClampToArena(BesideRocks(spot));
        }

        float off = Vector2.DistanceSquared(r.Pos, spot);
        if (inReach && off <= (r.Moving ? 0.09f : slack * slack)) return false;
        if (SpotIsDangerous(r, spot))
        {
            // Do what they can from here. Whoever cannot reach it from here takes a place at its side instead.
            if (inReach || !r.UpClose || target.Target == r) return false;
            Vector2 back = BackOf(r, target);
            float angle = FreeAngle(r, target, AngleBetween(back, Geometry.DirectionOr(r.Pos - target.Pos, back)), back, safe: true);
            spot = target.Pos + Geometry.Rotate(back, angle) * (target.Reach - 0.4f + r.SlotDepth);
            if (SpotIsDangerous(r, spot)) return false;
            r.SlotAngle = angle;
        }
        return !Walk(r, spot, 0.3f);
    }

    /// <summary>Where the places around an enemy are counted from.</summary>
    private Vector2 BackOf(Raider r, Enemy target) =>
        !target.IsBoss ? Geometry.DirectionOr(Boss.Pos - target.Pos, target.Facing) : r.Role == Role.Tank ? target.Facing : -target.Facing;

    /// <summary>Those with bad feet cannot stand still at the enemy. They shuffle to one side, always within reach, and need a moment to get going again.</summary>
    private bool Drifts(Raider r, Enemy target)
    {
        Personality p = r.Def.Personality;
        if (p.Footwork >= Personality.Usual || !r.UpClose || target.Target == r) return false;
        if (Time >= r.NextStrafeAt)
        {
            r.NextStrafeAt = Time + Habits.ShufflesEvery(p) * (0.6f + 0.8f * r.Dice.NextSingle());
            if (!InMelee(r, target)) return false;
            Vector2 back = BackOf(r, target);
            float now = AngleBetween(back, Geometry.DirectionOr(r.Pos - target.Pos, back)), step = (0.7f + 0.2f * Habits.ExtraSway(p)) / target.Reach;
            float side = r.Dice.Next(2) == 0 ? step : -step;
            r.SlotAngle = MathF.Abs(now + side) > WidestAt(r, target) ? now - side : now + side;
            r.DriftsUntil = Time + 1f;
        }
        if (Time >= r.DriftsUntil) return false;
        Vector2 spot = target.Pos + Geometry.Rotate(BackOf(r, target), r.SlotAngle) * (target.Reach - 0.4f + r.SlotDepth);
        if (!SpotIsDangerous(r, spot) && !Walk(r, spot, 0.3f)) return true;
        r.DriftsUntil = Time;
        r.NextActionAt = MathF.Max(r.NextActionAt, Time) + Habits.FindsFeet(p); // out of their rhythm
        return false;
    }

    /// <summary>In front of it, so it faces the raid. When it has strayed, on the far side of its place, to drag it back.</summary>
    private Vector2 WhereToHoldTheBoss(Enemy boss, float distance)
    {
        if (_tankAt is Vector2 sent) return sent;
        Vector2 astray = boss.Pos - _holdAt;
        float leash = _placed ? 2f : 9f; // unasked, he is held wherever he comes down
        if (astray.LengthSquared() >= leash * leash) return ClampToArena(_holdAt - Vector2.Normalize(astray) * distance);
        // Around it, never through it.
        Vector2 now = Geometry.DirectionOr(boss.Target!.Pos - boss.Pos, _holdWay);
        Vector2 spot = boss.Pos + (_turned ? Geometry.Rotate(now, Math.Clamp(AngleBetween(now, _holdWay), -0.7f, 0.7f)) : now) * distance;
        return IsOnRock(spot, RockSize + 0.7f) ? boss.Target!.Pos : spot; // a rock lies there: stay, and he comes
    }

    /// <summary>How far to turn the first to get the second, in radians.</summary>
    private static float AngleBetween(Vector2 a, Vector2 b) => MathF.Atan2(a.X * b.Y - a.Y * b.X, Vector2.Dot(a, b));

    private static float MeleeReach(Enemy e) => e.Reach + 1.3f;

    // ---- pressing buttons -----------------------------------------------------------------

    // What a healer sees when looking over the raid, refreshed by Triage.
    private Raider? _worst;
    private float _worstFraction;

    private void Triage(Raider healer)
    {
        _worst = null;
        float best = float.MaxValue;
        bool attentive = healer.Def.Personality.Awareness > 0.5f; // sees what others are already healing
        foreach (Raider o in Raiders)
        {
            if (!o.Alive) continue;
            float fraction = (o.Hp + (attentive ? o.IncomingHeal * 0.8f : 0f)) / o.MaxHp;
            bool tank = o.Role == Role.Tank;
            if (fraction >= (tank ? 0.88f : 0.8f)) continue;
            if (!CanHeal(healer, o)) continue;
            // Tanks first, themselves a little, and friends more than rivals.
            float score = fraction - (tank ? 0.18f : 0f) - (o == healer ? 0.08f : 0f) - 0.15f * BondBetween(healer, o);
            if (score < best) (_worst, best, _worstFraction) = (o, score, fraction);
        }
    }

    /// <summary>Presses the first button that makes sense. On the run only instants do.</summary>
    private bool PressKit(Raider r, Enemy enemy, bool onTheRun)
    {
        if (r.Role == Role.Healer) Triage(r);
        IReadOnlyList<SpellDef> kit = r.Kit;
        bool slipped = false;
        float kept = 0f; // for a spell that waits for the big hit
        for (int i = 0; i < kit.Count; i++)
        {
            SpellDef spell = kit[i];
            if (spell.Timed && WaitsForTheBigOne(r, spell)) { kept = CostOf(r, spell); continue; }
            if (spell.Leap is Leap.Front or Leap.Behind && LeavesTheirPlace(r, spell, enemy)) continue;
            if (Time < r.KitReadyAt[i] || (r.Saves && i == r.Special)) continue;
            if (onTheRun ? spell.CastTime > 0f && !spell.Mobile : spell.Use == Use.OnTheRun) continue;
            bool affordable = CanPay(r, spell) && (spell.Cost <= 0f || r.Fuel >= CostOf(r, spell) + kept);
            if (!affordable && !spell.Patient) continue;
            if (WhoFor(r, spell, enemy) is not Unit target) continue;
            if (r.Slips) { r.Slips = false; slipped = true; continue; }
            if (!affordable) return false;
            CastSpell(r, i, target);
            return true;
        }
        if (slipped) r.NextActionAt = Time + 0.6f; // there was only one right thing to do, and it takes them a moment to see it
        return false;
    }

    /// <summary>Whoever was sent somewhere does not jump back out of there.</summary>
    private bool LeavesTheirPlace(Raider r, SpellDef spell, Enemy enemy)
        => (r.OrderedSpot is not null || Time < r.FormationUntil) && Vector2.DistanceSquared(r.OrderedSpot ?? r.FormationSpot, WhereToJump(r, spell, enemy)) > 4f;

    /// <summary>Who this spell should go to right now, or nobody.</summary>
    private Unit? WhoFor(Raider r, SpellDef spell, Enemy enemy)
    {
        switch (spell.Use)
        {
            case Use.UnderAttack:
                foreach (Enemy e in Enemies) if (e.Alive && e.Target == r) return r;
                return null;
            case Use.Endangered:
                return r.HpFraction < 0.4f || (Boss.Casting is { Danger: Danger.TankHit } && Boss.CastTarget == r && Boss.CastEndsAt - Time < 1.5f) ? r : null;
            case Use.RaidHit:
                return (Boss.Casting is { Danger: Danger.RaidHit } && Boss.CastEndsAt - Time < 1f) || Wounded(0.5f) * 2 > Raiders.Count ? r : null;
            case Use.Wounds:
                return Wounded(spell.Below) < spell.Crowd ? null : spell.Aim == Aim.Chain || spell.Aura is { Pool: > 0f } ? _worst ?? r : r;
            case Use.Hurt:
                if (_worst is null || _worstFraction >= spell.Below || (spell.Eats is not null && !CarriesAny(_worst, spell.Eats, r))) return null;
                return spell.After is null || _worstFraction < 0.35f || CarriesAny(_worst, spell.After, r) ? _worst : null;
            case Use.Sore:
                return r.HpFraction < spell.Below ? r : null;
            case Use.Bond:
                return WhoToBond(r, spell);
            case Use.Empty:
                return r.Charges == 0 ? r : null;
            case Use.Dry:
                return r.Fuel < spell.Below ? r : null;
            case Use.Danger:
                return null;
            case Use.Far:
                float run = MeleeReach(enemy) + 2f, away = Vector2.DistanceSquared(r.Pos, enemy.Pos);
                return away > run * run && away < 784f && !SpotIsDangerous(r, WhereToJump(r, spell, enemy)) ? r : null;
            case Use.Scratched:
                return WhoLacks(r, spell);
            case Use.TankUpkeep:
                return Boss.Target is { Alive: true, Role: Role.Tank } tank && tank.HpFraction < 0.97f && CanHeal(r, tank) && !Carries(tank, spell.Aura!, r) ? tank : null;
            case Use.Rescue:
                return WhoNeedsRescue(r, spell);
            case Use.Stray:
                foreach (Enemy e in Enemies)
                {
                    if (!e.IsBoss && e.Alive && e.Def.Minds && e.Target is { Role: not Role.Tank } && InRange(r, spell, e)) return e;
                }
                if (InMelee(r, enemy)) return null;
                break;
            case Use.Missing:
                if (Carries(enemy, spell.Aura!, r)) return spell.Spreads ? NearestClean(r, spell) : null;
                break;
            case Use.Ripe:
                if (!enemy.Auras.Exists(a => a.Def.Id == spell.Eats && a.Source == r && a.Stacks >= a.Def.MaxStacks)) return null;
                break;
            case Use.Crowd:
                int hit = 0;
                foreach (Enemy e in Enemies) if (e.Alive && InBlast(enemy.Pos, spell.Radius, e)) hit++;
                if (hit < spell.Crowd) return null;
                break;
        }
        if (spell.Aura is { Field: > 0f } field) return InBlast(r.Pos, field.Field * 0.7f, enemy) ? r : null;
        if (spell.Aim == Aim.Self) return enemy.IsBoss || spell.Hides ? r : null; // save the big cooldowns for the boss
        return InRange(r, spell, enemy) ? enemy : null;
    }

    private Enemy? NearestClean(Raider r, SpellDef spell)
    {
        Enemy? best = null;
        foreach (Enemy e in Enemies)
        {
            if (!e.Alive || !InRange(r, spell, e) || Carries(e, spell.Aura!, r)) continue;
            if (best is null || Vector2.DistanceSquared(e.Pos, r.Pos) < Vector2.DistanceSquared(best.Pos, r.Pos)) best = e;
        }
        return best;
    }

    /// <summary>A hit meant for tanks is due before the spell would be ready again, but not in the next moment.</summary>
    private bool WaitsForTheBigOne(Raider r, SpellDef spell)
    {
        if (Boss.Target != r) return false;
        if (Boss.Casting is { Danger: Danger.TankHit }) return Boss.CastEndsAt - Time > 1.9f;
        for (int i = 0; i < Boss.Def.Abilities.Length; i++)
        {
            BossAbility a = Boss.Def.Abilities[i];
            if (a.Spell.Danger == Danger.TankHit && Phase >= a.FromPhase && Phase <= a.UntilPhase && Boss.AbilityReadyAt[i] + a.Spell.CastTime - Time < spell.Cooldown) return true;
        }
        return false;
    }

    private Raider? WhoToBond(Raider r, SpellDef spell)
    {
        Raider? best = null;
        int bonds = 0;
        foreach (Raider o in Raiders)
        {
            if (!o.Alive || o == r) continue;
            if (Carries(o, spell.Aura!, r)) { bonds++; continue; }
            if (!CanHeal(r, o, spell.Range)) continue;
            if (best is null || o.HpFraction < best.HpFraction) best = o;
        }
        return bonds < spell.Targets ? best : null;
    }

    private int Wounded(float below)
    {
        int n = 0;
        foreach (Raider o in Raiders) if (o.Alive && o.HpFraction < below) n++;
        return n;
    }

    private static bool CarriesAny(Unit unit, string aura, Raider by) => unit.Auras.Exists(a => a.Def.Id == aura && a.Source == by);

    private static bool InMelee(Raider r, Enemy e) => Vector2.DistanceSquared(r.Pos, e.Pos) <= MeleeReach(e) * MeleeReach(e);

    private bool InRange(Raider r, SpellDef spell, Enemy e)
    {
        float range = spell.Melee ? MeleeReach(e) : MathF.Min(spell.Range, ShotRange);
        return Vector2.DistanceSquared(r.Pos, e.Pos) <= range * range && (spell.Melee || Sees(r.Pos, e.Pos));
    }

    private const float ShotRange = 24f, HealRange = 21f;

    private bool CanHeal(Raider healer, Raider who, float range = HealRange)
    {
        range = MathF.Min(range, HealRange);
        return healer == who || (Vector2.DistanceSquared(healer.Pos, who.Pos) <= range * range && Sees(healer.Pos, who.Pos));
    }

    /// <summary>
    /// Somebody is badly hurt where no heal reaches them. The healer goes looking: roughly the right way, as well as they can
    /// tell, and corrects it every few steps. True while on the way.
    /// </summary>
    private bool LookForTheHurt(Raider r)
    {
        if (r.Role != Role.Healer || Time < r.HoldUntil || Time < r.FormationUntil || r.Duty is not null || Time < r.TangledUntil) return false;
        Raider? lost = null;
        float worst = 0.65f;
        foreach (Raider o in Raiders)
        {
            if (!o.Alive || o == r) continue;
            if (CanHeal(r, o))
            {
                // Enough to do right here. But whoever is on the way goes on until nobody is just barely in reach, or they would turn around at every step.
                if (o.HpFraction < 0.5f && (Time >= r.SearchUntil || CanHeal(r, o, HealRange - 1f))) return false;
                continue;
            }
            if (o.HpFraction < worst) (lost, worst) = (o, o.HpFraction);
        }
        if (lost is null)
        {
            // A few steps more, or the next step apart from somebody would put them out of reach again.
            r.SearchUntil -= 2f * Dt;
            if (Time < r.SearchUntil && !SpotIsDangerous(r, r.SearchSpot)) return !Walk(r, r.SearchSpot, 0.3f);
            r.SearchUntil = 0f;
            return false;
        }
        if (Time >= r.SearchUntil)
        {
            float eye = r.Def.Personality.Awareness, astray = (Roll() - 0.5f) * 2f * (1.1f - 0.7f * eye);
            Vector2 way = lost.Pos - r.Pos;
            if (!Sees(r.Pos, lost.Pos)) astray += r.Index % 2 == 0 ? 1f : -1f; // around the rock
            r.SearchSpot = BesideRocks(ClampToArena(r.Pos + Geometry.Rotate(Geometry.DirectionOr(way, r.Facing), astray) * 6f));
            r.SearchUntil = Time + 0.9f;
            if (Roll() < 0.4f) Say(r, Moment.Searching, lost);
        }
        if (SpotIsDangerous(r, r.SearchSpot)) return false;
        r.NextStrafeAt = Time + 6f; // and stays around there for a while
        r.HomeOffset = r.SearchSpot - Anchor;
        return !Walk(r, r.SearchSpot, 0.3f);
    }

    /// <summary>Still carries this raider's copy of the aura, at full stacks and with time left.</summary>
    private bool Carries(Unit unit, AuraDef aura, Raider by)
    {
        foreach (Aura a in unit.Auras)
        {
            if (a.Def.Id == aura.Id && (!aura.PerSource || a.Source == by)) return a.ExpiresAt - Time > 1.5f;
        }
        return false;
    }

    private Raider? WhoLacks(Raider healer, SpellDef spell)
    {
        Raider? best = null;
        float lowest = 0.9f;
        foreach (Raider o in Raiders)
        {
            if (!o.Alive) continue;
            float fraction = o.HpFraction - 0.1f * BondBetween(healer, o);
            if (fraction >= lowest || !CanHeal(healer, o)) continue;
            Aura? mine = null;
            foreach (Aura a in o.Auras) if (a.Def.Id == spell.Aura!.Id && a.Source == healer) mine = a;
            if (mine is not null && mine.Stacks >= spell.Aura!.MaxStacks && mine.ExpiresAt - Time > 1.5f) continue;
            (best, lowest) = (o, fraction);
        }
        return best;
    }

    /// <summary>Protective cooldowns go to whoever is about to die. Friends get theirs sooner, rivals later.</summary>
    private Raider? WhoNeedsRescue(Raider r, SpellDef spell)
    {
        float alert = r.Def.Personality.Awareness;
        bool tankHit = Boss.Casting is { Danger: Danger.TankHit } && Boss.CastEndsAt - Time < 1.4f;
        Raider? best = null;
        float lowest = float.MaxValue;
        foreach (Raider o in Raiders)
        {
            if (o == r || !o.Alive || Time < o.DefensiveUntil) continue;
            float bond = BondBetween(r, o);
            float line = 0.32f + 0.18f * bond + (o.Role == Role.Tank ? 0.08f : 0f);
            if (tankHit && Boss.CastTarget == o && Roll() < alert * 0.1f) line = 0.95f;
            if (o.HpFraction > line || o.HpFraction >= lowest) continue;
            if (!CanHeal(r, o, spell.Range)) continue;
            (best, lowest) = (o, o.HpFraction);
        }
        if (best is not null) Cover(r, best);
        return best;
    }
}
