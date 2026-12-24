using System.Numerics;

namespace RaidFight.Sim;

/// <summary>
/// What raiders are to each other. Bonds and morale never change damage directly: they change who gets
/// healed first, who hurries, who hesitates, who gets warned and who gets the blame.
/// </summary>
public sealed partial class Fight
{
    private const float Friend = 0.3f, Rival = -0.3f;

    private readonly Random _chatter; // words only, so new lines never change how a fight plays out
    private readonly float[,] _bonds;
    private int _kickers = 1;
    private float _quietUntil;
    private Raider? _refusedSoak;
    private readonly List<(float At, Raider By, Moment Moment, Raider About)> _replies = new();

    /// <summary>How the first feels about the second right now, -1..1. Blame during a fight can sour it.</summary>
    public float BondBetween(Raider a, Raider b) => _bonds[a.Index, b.Index];

    private static float[,] ReadBonds(RaiderDef[] raid)
    {
        var bonds = new float[raid.Length, raid.Length];
        var index = new Dictionary<string, int>();
        for (int i = 0; i < raid.Length; i++) index[raid[i].Id] = i;
        for (int pass = 0; pass < 2; pass++) // first what others feel, then their own word on it
        for (int i = 0; i < raid.Length; i++)
        {
            foreach (Bond b in raid[i].Bonds)
            {
                if (!index.TryGetValue(b.OtherId, out int j) || i == j) continue;
                float value = Math.Clamp(b.Value, -1f, 1f);
                if (pass == 0) bonds[j, i] = value;
                else bonds[i, j] = value;
            }
        }
        return bonds;
    }

    private void StepSocial()
    {
        for (int i = 0; i < _replies.Count; i++)
        {
            var (at, by, moment, about) = _replies[i];
            if (at > Time) continue;
            _replies.RemoveAt(i--);
            if (by.Alive) Say(by, moment, about);
        }
        if (_tick % 10 != 1) return;
        _kickers = 0;
        foreach (Raider r in Raiders) if (r.Alive && r.Role != Role.Healer) _kickers++;
        _kickers = Math.Max(1, _kickers);

        foreach (Raider r in Raiders)
        {
            if (!r.Alive) continue;
            r.Morale += (r.Def.Morale - r.Morale) * 0.005f;
            if (r.Role is Role.Melee or Role.Ranged && Time > 12f) WatchTheMeter(r);
            if (Time < r.NextFavourAt) continue;
            WarnFriends(r);
            SteadyOthers(r);
        }
    }

    /// <summary>Rivals who are close on the damage meter race each other, and take risks to win.</summary>
    private void WatchTheMeter(Raider r)
    {
        bool was = r.Racing;
        r.Racing = false;
        foreach (Raider o in Raiders)
        {
            if (!o.Alive || o.Role is Role.Tank or Role.Healer || BondBetween(r, o) > Rival) continue;
            if (MathF.Abs(r.DamageDone - o.DamageDone) > 0.15f * MathF.Max(r.DamageDone, o.DamageDone)) continue;
            r.Racing = true;
            if (!was)
            {
                Emit(EventKind.Social, r.Id, o.Id, Social.Race);
                Say(r, r.DamageDone >= o.DamageDone ? Moment.RaceAhead : Moment.RaceBehind, o);
            }
            return;
        }
    }

    /// <summary>The attentive shout when a friend is standing in something and has not seen it.</summary>
    private void WarnFriends(Raider r)
    {
        if (r.Def.Personality.Awareness < 0.55f) return;
        foreach (Raider o in Raiders)
        {
            if (!o.Alive || BondBetween(r, o) < Friend || Vector2.DistanceSquared(o.Pos, r.Pos) > 225f) continue;
            foreach (Hazard h in Hazards)
            {
                if (h.NoticedAt[o.Index] < Time + 0.25f || Time - h.SpawnedAt < 0.4f || !Fears(o, h) || !h.Threatens(o.Pos)) continue;
                h.NoticedAt[o.Index] = Time + 0.15f;
                r.NextFavourAt = Time + 6f;
                Emit(EventKind.Social, r.Id, o.Id, Social.Warn);
                Say(r, Moment.WarnFriend, o);
                return;
            }
        }
    }

    /// <summary>The unshakeable calm down whoever is losing their nerve beside them.</summary>
    private void SteadyOthers(Raider r)
    {
        if (r.Def.Personality.Composure < 0.75f || r.Stress > 0.5f) return;
        Raider? shakiest = null;
        foreach (Raider o in Raiders)
        {
            if (o == r || !o.Alive || o.Stress < 0.5f || BondBetween(r, o) <= Rival) continue;
            if (Vector2.DistanceSquared(o.Pos, r.Pos) > 100f) continue;
            if (shakiest is null || o.Stress > shakiest.Stress) shakiest = o;
        }
        if (shakiest is null) return;
        shakiest.Stress = MathF.Max(0f, shakiest.Stress - 0.3f);
        shakiest.Morale = MathF.Min(1f, shakiest.Morale + 0.04f);
        r.NextFavourAt = Time + 10f;
        Emit(EventKind.Social, r.Id, shakiest.Id, Social.Steady);
        Say(r, Moment.Steady, shakiest);
    }

    private void Cover(Raider by, Raider friend)
    {
        if (BondBetween(by, friend) < Friend)
        {
            Say(by, Moment.Rescue, friend);
            return;
        }
        friend.Morale = MathF.Min(1f, friend.Morale + 0.05f);
        Emit(EventKind.Social, by.Id, friend.Id, Social.Cover);
        Say(by, Moment.CoverFriend, friend);
    }

    private void PraiseTheKick(Raider kicker)
    {
        foreach (Raider o in Raiders)
        {
            if (o == kicker || !o.Alive || BondBetween(o, kicker) < Friend) continue;
            Emit(EventKind.Social, o.Id, kicker.Id, Social.Praise);
            Reply(o, Moment.Praise, kicker);
            return;
        }
    }

    private void Mourn(Raider fallen)
    {
        Raider? friend = null, rival = null;
        foreach (Raider r in Raiders)
        {
            if (!r.Alive) continue;
            float bond = BondBetween(r, fallen);
            float weight = (0.05f + 0.25f * MathF.Max(0f, bond)) * MathF.Min(1f, 5f / Raiders.Count + (bond > Friend ? 1f : 0f));
            r.Morale = MathF.Max(0f, r.Morale - weight);
            r.Stress = MathF.Min(r.Has(Quirk.Unshaken) ? 0.3f : 1f, r.Stress + weight * 1.6f * (1.2f - r.Def.Personality.Composure));
            if (bond >= Friend && (friend is null || bond > BondBetween(friend, fallen))) friend = r;
            if (bond <= Rival && rival is null) rival = r;
        }
        if (friend is not null)
        {
            Emit(EventKind.Social, friend.Id, fallen.Id, Social.Grieve);
            Say(friend, Moment.FriendDown, fallen);
        }
        else if (rival is not null) Say(rival, Moment.RivalDown, fallen);
    }

    // ---- blame ----------------------------------------------------------------------------

    private void BlameTheMissedKick()
    {
        Raider? culprit = null;
        foreach (Raider r in Raiders)
        {
            if (r.Alive && r.Role != Role.Healer && Time >= r.InterruptReadyAt && (culprit is null || Roll() < 0.33f)) culprit = r;
        }
        if (culprit is not null && Accuser(culprit) is Raider by) Blame(by, culprit, Moment.BlameKick);
    }

    private void BlameTheEmptySoak(Hazard h)
    {
        Raider? culprit = _refusedSoak is { Alive: true } ? _refusedSoak : null;
        _refusedSoak = null;
        if (culprit is null)
        {
            foreach (Raider r in Raiders)
            {
                if (!r.Alive || r == Boss.Target || h.Contains(r.Pos)) continue;
                if (culprit is null || Vector2.DistanceSquared(r.Pos, h.Center) < Vector2.DistanceSquared(culprit.Pos, h.Center)) culprit = r;
            }
        }
        if (culprit is not null && Accuser(culprit) is Raider by) Blame(by, culprit, Moment.BlameSoak);
    }

    private void BlameTheCarrier(Raider victim, Raider carrier)
    {
        if (carrier.Alive && (BondBetween(victim, carrier) < 0.1f || victim.Def.Personality.Composure < 0.5f)) Blame(victim, carrier, Moment.BlameMark);
    }

    /// <summary>Rivals point fingers first, then whoever has the shortest temper. Friends keep quiet.</summary>
    private Raider? Accuser(Raider culprit)
    {
        Raider? best = null;
        float worst = float.MaxValue;
        foreach (Raider r in Raiders)
        {
            if (r == culprit || !r.Alive || Time < r.NextFavourAt || BondBetween(r, culprit) >= Friend) continue;
            float temper = r.Def.Personality.Composure + BondBetween(r, culprit) * 0.8f;
            if (temper < worst) (best, worst) = (r, temper);
        }
        return worst < 0.75f ? best : null;
    }

    private void Blame(Raider by, Raider culprit, Moment moment)
    {
        if (Time < by.NextFavourAt) return;
        by.NextFavourAt = Time + 8f;
        culprit.Morale = MathF.Max(0f, culprit.Morale - 0.06f);
        culprit.Stress = MathF.Min(culprit.Has(Quirk.Unshaken) ? 0.3f : 1f, culprit.Stress + 0.12f * (1.2f - culprit.Def.Personality.Composure));
        _bonds[culprit.Index, by.Index] = MathF.Max(-1f, _bonds[culprit.Index, by.Index] - 0.08f);
        Emit(EventKind.Social, by.Id, culprit.Id, Social.Blame);
        Reply(by, moment, culprit);
    }

    // ---- speech ---------------------------------------------------------------------------

    /// <summary>Speaks if they have not just spoken and nobody is talking over them.</summary>
    private void Say(Raider r, Moment moment, Raider? about = null)
    {
        bool matters = moment is Moment.FriendDown or Moment.Raised or Moment.Raising or Moment.CheatDeath or Moment.WarnFriend;
        if (Time < r.NextCalloutAt || Time < (matters ? _quietUntil - SmallTalk + 1.5f : _quietUntil)) return;
        r.NextCalloutAt = Time + (matters ? 5f : 25f);
        _quietUntil = Time + SmallTalk;
        Shout(r, moment, about);
    }

    /// <summary>A comment on what somebody just did, after a beat.</summary>
    private void Reply(Raider r, Moment moment, Raider about) => _replies.Add((Time + 0.7f, r, moment, about));

    private const float SmallTalk = 12f; // seconds of quiet after anybody spoke, unless it matters

    /// <summary>One voice answers the leader. "Moving!" every second tells nobody anything, but "I can't" always does.</summary>
    private void Answer(Raider r, Moment moment)
    {
        bool refuses = moment is Moment.CannotKick or Moment.NotReady or Moment.NotATank or Moment.AlreadyDead or Moment.WontSave or Moment.InTheFire;
        if (Time < (refuses ? _answeredUntil - 2f : _answeredUntil)) return;
        _answeredUntil = Time + 4f;
        _quietUntil = MathF.Max(_quietUntil, Time + 4f);
        Shout(r, moment);
    }

    private float _answeredUntil;

    /// <summary>Said whatever else is going on.</summary>
    private void Shout(Raider r, Moment moment, Raider? about = null) =>
        Emit(EventKind.Callout, r.Id, about?.Id, Callouts.Pick(moment, r, about, _chatter, _heard));

    private readonly Queue<string> _heard = new();
}
