using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// Plain data that crosses to C++. RaidRules.h holds the same structs; BridgeTests compares the two.
// Names travel as numbers: ask rf_text once for what a number says. 0 means nobody or nothing.

[StructLayout(LayoutKind.Sequential)]
public struct RfState { public float Time, ArenaRadius, BurstAt, BurstUntil, NextPhase, PulledAt, PullAt, Rage, RaiseAt, PullRadius; public int NextPhaseCall, Over, Won, Units, Zones, Events, Raises, BurstArmed, Teaches; public float SilentUntil, CoLeaderRage, EnrageAt; }

[StructLayout(LayoutKind.Sequential)]
public struct RfUnit
{
    public int Id, Name, Kind, Role, Alive, Moving, Casting, CastTarget, CanStop, Harm;
    public float X, Y, FaceX, FaceY, Hp, MaxHp, Shield, CastStart, CastEnd, Stress, InterruptAt, DefensiveAt, TauntAt, DispelAt, DamageDone;
    public int Special, Saves;
    public float SpecialAt, SpecialCool;
    public int Resource, Charges, MostCharges, Poison;
    public float Fuel;
    public int Missing;
}

[StructLayout(LayoutKind.Sequential)]
public struct RfZone
{
    public int Id, Spell, Shape, School, Impacted, Soak, SoakNeeded, SoakInside, Gaps;
    public float X, Y, DirX, DirY, Radius, InnerRadius, HalfAngle, HalfWidth, SpawnedAt, ImpactAt, ExpiresAt, Turns;
}

[StructLayout(LayoutKind.Sequential)]
public struct RfEvent { public int Kind, Source, Target, Text, Zone, School; public float Time, Amount, Duration; }

[StructLayout(LayoutKind.Sequential)]
public struct RfTimer { public int Spell, Name, School, Call; public float At; }

[StructLayout(LayoutKind.Sequential)]
public struct RfLesson { public int Spell, Title, Text, Call; }

[StructLayout(LayoutKind.Sequential)]
public unsafe struct RfChoice { public int Title, Text; public fixed int Names[4]; public fixed int Texts[4]; }

[StructLayout(LayoutKind.Sequential)]
public struct RfPerson { public int Id, Temper; public float Awareness, Greed, Composure, Discipline; }

[StructLayout(LayoutKind.Sequential)]
public struct RfAura { public int Unit, Id, Name, School, Stacks, Harmful, Cleansable, Source; public float ExpiresAt, Duration; }

[StructLayout(LayoutKind.Sequential)]
public struct RfMeter { public int Unit, Kicks, Dispels, Falls; public float Damage, Healing, Taken, Avoidable; }

[StructLayout(LayoutKind.Sequential)]
public struct RfHit { public int Source, What, School; public float Time, Amount, HpAfter; }

[StructLayout(LayoutKind.Sequential)]
public struct RfBoss { public int Name, Title, Intro, Story, Moves; }

[StructLayout(LayoutKind.Sequential)]
public struct RfMove { public int Spell, Name, School, Call, Text; public float From; }

/// <summary>
/// The fight behind a handful of C functions. Every function answers -1 when something went wrong and never lets an
/// exception out, because one would take the whole game down; rf_error says what it was. One thread per fight.
/// </summary>
public static unsafe partial class Exports
{
    private sealed record Session(Fight Fight, Leader Leader);

    private static readonly object Gate = new();
    private static readonly Dictionary<int, Session> Sessions = new();
    private static readonly Dictionary<string, int> Numbers = new();
    private static readonly List<string> Texts = [""];
    private static int _next;
    [ThreadStatic] private static string? _error;

    private static int Number(string? text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        lock (Gate)
        {
            if (Numbers.TryGetValue(text, out int n)) return n;
            Texts.Add(text);
            return Numbers[text] = Texts.Count - 1;
        }
    }

    private static Session Get(int fight)
    {
        lock (Gate) return Sessions.TryGetValue(fight, out Session? s) ? s : throw new ArgumentException($"There is no fight {fight}.");
    }

    private static string Read(byte* text) => Marshal.PtrToStringUTF8((nint)text) ?? "";
    private static int Fail(Exception e) { _error = e.Message; return -1; }

    /// <summary>Copies text with a closing zero. Answers its full length in bytes, so a caller can see it was cut short.</summary>
    private static int Write(string text, byte* into, int room)
    {
        int length = System.Text.Encoding.UTF8.GetByteCount(text);
        if (into is null || room <= 0) return length;
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(text);
        int n = Math.Min(length, room - 1);
        while (n > 0 && n < length && (bytes[n] & 0xC0) == 0x80) n--; // never half a letter
        bytes.AsSpan(0, n).CopyTo(new Span<byte>(into, n));
        into[n] = 0;
        return length;
    }

    /// <summary>Starts a fight with a generated raid and answers its handle, 1 or more. With waits, nothing begins before rf_pull.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_start", CallConvs = [typeof(CallConvCdecl)])]
    public static int Start(byte* boss, int difficulty, int size, int seed, int waits)
    {
        try
        {
            string id = Read(boss);
            EncounterDef encounter = Encounters.Get(id);
            if (!Enum.IsDefined((Difficulty)difficulty)) throw new ArgumentException($"There is no difficulty {difficulty}.");
            if (size is not (5 or 10 or 20 or 40)) throw new ArgumentException("A raid is 5, 10, 20 or 40 people.");
            var fight = new Fight(seed, encounter.At((Difficulty)difficulty), size == 5 ? Roster.Starting : Roster.Generate(seed, size), waits != 0);
            lock (Gate) { Sessions[++_next] = new Session(fight, new Leader(seed)); return _next; }
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>One step of 1/20 second. With lead, a script gives the orders.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_step", CallConvs = [typeof(CallConvCdecl)])]
    public static int Step(int fight, int lead)
    {
        try
        {
            Session s = Get(fight);
            if (s.Fight.Over) { s.Fight.Events.Clear(); return 0; }
            s.Fight.Step();
            if (lead != 0) s.Leader.Lead(s.Fight);
            return 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_state", CallConvs = [typeof(CallConvCdecl)])]
    public static int State(int fight, RfState* into)
    {
        try
        {
            Fight f = Get(fight).Fight;
            *into = new RfState { Time = f.Time, ArenaRadius = f.ArenaRadius, BurstAt = f.BurstReadyAt, BurstUntil = f.BurstUntil, NextPhase = f.NextPhase().Health, PulledAt = f.PulledAt, PullAt = f.PullAt, Rage = f.Rage, RaiseAt = f.RaiseBackAt, Raises = f.Raises, PullRadius = f.PullRadius, BurstArmed = f.BurstArmed ? 1 : 0, Teaches = f.Teaches ? 1 : 0, NextPhaseCall = (int?)f.NextPhase().Call ?? -1, Over = f.Over ? 1 : 0, Won = f.Won ? 1 : 0, Units = f.Raiders.Count + f.Enemies.Count, Zones = f.Hazards.Count, Events = f.Events.Count, SilentUntil = f.SilentUntil, CoLeaderRage = f.CoLeaderRage, EnrageAt = f.Encounter.EnrageAt < 3600f ? f.Encounter.EnrageAt : 0f };
            return 0;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>Raiders first, in raid order, then enemies with the boss first. Answers how many were written.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_units", CallConvs = [typeof(CallConvCdecl)])]
    public static int Units(int fight, RfUnit* into, int room)
    {
        try
        {
            Fight f = Get(fight).Fight;
            int n = 0;
            foreach (Raider r in f.Raiders) if (n < room) into[n++] = Of(r, r.Def.Class, (int)r.Role) with
            {
                Stress = r.Stress, InterruptAt = r.InterruptReadyAt, DefensiveAt = r.DefensiveReadyAt, TauntAt = r.TauntReadyAt, DispelAt = r.DispelReadyAt, DamageDone = r.DamageDone, Harm = Worst(r),
                Special = r.Special < 0 ? 0 : Number(r.Kit[r.Special].Name), SpecialAt = r.Special < 0 ? 0 : r.ReadyAt(r.Special), SpecialCool = r.Special < 0 ? 0 : r.Kit[r.Special].Cooldown, Saves = r.Saves ? 1 : 0,
                Resource = (int)r.Class.Resource, Charges = r.Charges, MostCharges = r.MostCharges, Fuel = r.Fuel, Missing = f.IsMissing(r) ? 1 : 0,
            };
            foreach (Enemy e in f.Enemies) if (n < room) into[n++] = Of(e, e.Def.Id, e.IsBoss ? 100 : e.Def.Twin ? 102 : 101) with { Poison = e.FindAura("venom")?.Stacks ?? 0 };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>What everybody carries, raiders first. Answers how many were written.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_auras", CallConvs = [typeof(CallConvCdecl)])]
    public static int Auras(int fight, RfAura* into, int room)
    {
        try
        {
            Fight f = Get(fight).Fight;
            int n = 0;
            foreach (Unit u in f.Raiders.Concat<Unit>(f.Enemies))
            foreach (Aura a in u.Auras)
            {
                if (n >= room) return n;
                into[n++] = new RfAura { Unit = Number(u.Id), Id = Number(a.Id), Name = Number(a.Name), School = (int)a.Def.School, Stacks = a.Stacks, Harmful = a.Def.Harmful ? 1 : 0, Cleansable = a.Def.Cleansable ? 1 : 0, Source = Number(a.SourceId), ExpiresAt = a.ExpiresAt, Duration = a.Def.Duration };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>What everybody has done so far, in raid order.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_meters", CallConvs = [typeof(CallConvCdecl)])]
    public static int Meters(int fight, RfMeter* into, int room)
    {
        try
        {
            int n = 0;
            foreach (Raider r in Get(fight).Fight.Raiders)
                if (n < room) into[n++] = new RfMeter { Unit = Number(r.Id), Kicks = r.Kicks, Dispels = r.Dispels, Falls = r.Falls, Damage = r.DamageDone, Healing = r.HealingDone, Taken = r.DamageTaken, Avoidable = r.AvoidableTaken };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>The latest hits on a raider, oldest first. For somebody who fell it ends with what killed them.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_recap", CallConvs = [typeof(CallConvCdecl)])]
    public static int Recap(int fight, byte* who, RfHit* into, int room)
    {
        try
        {
            if (Get(fight).Fight.Find(Read(who)) is not Raider r) throw new ArgumentException("There is no such raider.");
            int n = 0;
            foreach (HitTaken h in r.LastHits) if (n < room) into[n++] = new RfHit { Source = Number(h.Source), What = Number(h.What), School = (int)h.School, Time = h.Time, Amount = h.Amount, HpAfter = h.HpAfter };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>What the raiders are like, in raid order. Answers how many were written.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_people", CallConvs = [typeof(CallConvCdecl)])]
    public static int People(int fight, RfPerson* into, int room)
    {
        try
        {
            int n = 0;
            foreach (Raider r in Get(fight).Fight.Raiders)
            {
                if (n >= room) break;
                Personality p = r.Def.Personality;
                into[n++] = new RfPerson { Id = Number(r.Id), Temper = Number(r.Def.Temper), Awareness = p.Awareness, Greed = p.Greed, Composure = p.Composure, Discipline = p.Discipline };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    private static int Worst(Raider r)
    {
        int most = 0;
        foreach (Aura a in r.Auras) if (a.Def.Harmful) most = Math.Max(most, a.Stacks);
        return most;
    }

    private static RfUnit Of(Unit u, string kind, int role) => new()
    {
        Id = Number(u.Id), Name = Number(u.Name), Kind = Number(kind), Role = role, Alive = u.Alive ? 1 : 0, Moving = u.Moving ? 1 : 0,
        Casting = Number(u.Casting?.Id), CastTarget = Number(u.CastTargetId), CanStop = u.Casting is { Interruptible: true } ? 1 : 0, X = u.Pos.X, Y = u.Pos.Y, FaceX = u.Facing.X, FaceY = u.Facing.Y,
        Hp = u.Hp, MaxHp = u.MaxHp, Shield = u.Shield, CastStart = u.CastStartedAt, CastEnd = u.CastEndsAt,
    };

    [UnmanagedCallersOnly(EntryPoint = "rf_zones", CallConvs = [typeof(CallConvCdecl)])]
    public static int Zones(int fight, RfZone* into, int room)
    {
        try
        {
            int n = 0;
            foreach (Hazard h in Get(fight).Fight.Hazards)
            {
                if (n >= room) break;
                into[n++] = new RfZone
                {
                    Id = h.Id, Spell = Number(h.SpellId), Shape = (int)h.Shape, School = (int)h.School, Impacted = h.Impacted ? 1 : 0, Soak = h.Soak ? 1 : 0,
                    SoakNeeded = h.SoakNeeded, SoakInside = h.SoakersInside, Gaps = h.Gaps, X = h.Center.X, Y = h.Center.Y, DirX = h.Direction.X, DirY = h.Direction.Y,
                    Radius = h.Radius, InnerRadius = h.InnerRadius, HalfAngle = h.HalfAngle, HalfWidth = h.HalfWidth, SpawnedAt = h.SpawnedAt, ImpactAt = h.ImpactAt, ExpiresAt = h.ExpiresAt, Turns = h.TurnRate,
                };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>What happened in the latest step.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_events", CallConvs = [typeof(CallConvCdecl)])]
    public static int Events(int fight, RfEvent* into, int room)
    {
        try
        {
            int n = 0;
            foreach (FightEvent e in Get(fight).Fight.Events)
            {
                if (n >= room) break;
                into[n++] = new RfEvent { Kind = (int)e.Kind, Source = Number(e.SourceId), Target = Number(e.TargetId), Text = Number(e.Text), Zone = e.HazardId, School = (int)e.School, Time = e.Time, Amount = e.Amount, Duration = e.Duration };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>Who is a raider's id or a group such as "*" or "@healers". Target may be null.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_order", CallConvs = [typeof(CallConvCdecl)])]
    public static int Order(int fight, byte* who, int kind, float x, float y, byte* target)
    {
        try
        {
            if (!Enum.IsDefined((OrderKind)kind)) throw new ArgumentException($"There is no order {kind}.");
            Get(fight).Fight.Issue(new Order(Read(who), (OrderKind)kind, new Vector2(x, y), target is null ? null : Read(target)));
            return 0;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>The player shouts a <see cref="CallKind"/>. Answers 1, or 0 while that call is on cooldown.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_call", CallConvs = [typeof(CallConvCdecl)])]
    public static int Call(int fight, int kind)
    {
        try
        {
            if (!Enum.IsDefined((CallKind)kind)) throw new ArgumentException($"There is no call {kind}.");
            return Get(fight).Fight.Call((CallKind)kind) ? 1 : 0;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>When each call is ready again, in the order of <see cref="CallKind"/>.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_calls", CallConvs = [typeof(CallConvCdecl)])]
    public static int Calls(int fight, float* into, int room)
    {
        try
        {
            Fight f = Get(fight).Fight;
            int n = 0;
            foreach (CallKind kind in Enum.GetValues<CallKind>()) if (n < room) into[n++] = f.CallReadyAt(kind);
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>How well a call would fit the raid as it is now, 0..1, for every quarter of a second from 0 seconds ahead. Answers how many were written.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_curve", CallConvs = [typeof(CallConvCdecl)])]
    public static int Curve(int fight, float* into, int room)
    {
        try
        {
            Fight f = Get(fight).Fight;
            for (int i = 0; i < room; i++) into[i] = f.Readiness(i * 0.25f);
            return room;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>What the player has to decide right now. Answers how many options there are, or 0.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_choice", CallConvs = [typeof(CallConvCdecl)])]
    public static int Choice(int fight, RfChoice* into)
    {
        try
        {
            if (Get(fight).Fight.Offer is not Choice c) return 0;
            *into = new RfChoice { Title = Number(c.Title), Text = Number(c.Text) };
            int n = Math.Min(4, c.Options.Length);
            for (int i = 0; i < n; i++) (into->Names[i], into->Texts[i]) = (Number(c.Options[i].Name), Number(c.Options[i].Text));
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>Answers the choice; -1 says nothing. Answers 1 if the raid heard something.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_choose", CallConvs = [typeof(CallConvCdecl)])]
    public static int Choose(int fight, int option)
    {
        try { return Get(fight).Fight.Choose(option) ? 1 : 0; }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>Before the pull: puts a raider there at once. Answers 1, or 0 if it is too close to the boss or too late.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_place", CallConvs = [typeof(CallConvCdecl)])]
    public static int Place(int fight, byte* who, float x, float y)
    {
        try { return Get(fight).Fight.PutAt(Read(who), new Vector2(x, y)) ? 1 : 0; }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>Counts down from three. Answers 1, or 0 if that has already begun.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_pull", CallConvs = [typeof(CallConvCdecl)])]
    public static int Pull(int fight)
    {
        try { return Get(fight).Fight.Pull() ? 1 : 0; }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>How much rage each call would cost right now, in the order of <see cref="CallKind"/>, and then each order to the whole raid, in the order of <see cref="OrderKind"/>.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_prices", CallConvs = [typeof(CallConvCdecl)])]
    public static int CallPrices(int fight, float* into, int room)
    {
        try
        {
            Fight f = Get(fight).Fight;
            int n = 0;
            foreach (CallKind kind in Enum.GetValues<CallKind>()) if (n < room) into[n++] = f.PriceNow(kind);
            foreach (OrderKind kind in Enum.GetValues<OrderKind>()) if (n < room) into[n++] = f.PriceNow(kind);
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>When each order can be given again, in the order of <see cref="OrderKind"/>.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_ready", CallConvs = [typeof(CallConvCdecl)])]
    public static int Ready(int fight, float* into, int room)
    {
        try
        {
            Fight f = Get(fight).Fight;
            int n = 0;
            foreach (OrderKind kind in Enum.GetValues<OrderKind>()) if (n < room) into[n++] = f.OrderReadyAt(kind);
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [ThreadStatic] private static List<BossTimer>? _timers;

    /// <summary>What the boss does next, soonest first.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_timers", CallConvs = [typeof(CallConvCdecl)])]
    public static int Timers(int fight, RfTimer* into, int room)
    {
        try
        {
            _timers ??= [];
            Get(fight).Fight.Upcoming(_timers);
            int n = 0;
            foreach (BossTimer t in _timers) if (n < room) into[n++] = new RfTimer { Spell = Number(t.SpellId), Name = Number(t.Name), School = (int)t.School, Call = (int)t.Call, At = t.At };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>Who a boss is, without a fight.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_boss", CallConvs = [typeof(CallConvCdecl)])]
    public static int Boss(byte* boss, RfBoss* into)
    {
        try
        {
            EncounterDef e = Encounters.Get(Read(boss));
            *into = new RfBoss { Name = Number(e.Name), Title = Number(e.Title), Intro = Number(e.Intro), Story = Number(e.Story), Moves = e.Briefing.Length };
            return 0;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>What a boss does, for reading before the fight.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_boss_moves", CallConvs = [typeof(CallConvCdecl)])]
    public static int BossMoves(byte* boss, RfMove* into, int room)
    {
        try
        {
            int n = 0;
            foreach (PreviewLine p in Preview.Of(Encounters.Get(Read(boss))))
                if (n < room) into[n++] = new RfMove { Spell = Number(p.SpellId), Name = Number(p.Name), School = (int)p.School, Call = (int?)p.Call ?? -1, Text = Number(p.Text), From = p.From };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>The cards for what is new about this boss.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_lessons", CallConvs = [typeof(CallConvCdecl)])]
    public static int Lessons(int fight, RfLesson* into, int room)
    {
        try
        {
            int n = 0;
            Fight f = Get(fight).Fight;
            if (f.Teaches) foreach (Teaching t in f.Encounter.Teaches) if (n < room) into[n++] = new RfLesson { Spell = Number(t.SpellId), Title = Number(t.Title), Text = Number(t.Text), Call = (int)t.Answer };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_text", CallConvs = [typeof(CallConvCdecl)])]
    public static int Text(int number, byte* into, int room)
    {
        try
        {
            string text;
            lock (Gate) text = number >= 0 && number < Texts.Count ? Texts[number] : throw new ArgumentException($"There is no text {number}.");
            return Write(text, into, room);
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>What went wrong last on this thread.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_error", CallConvs = [typeof(CallConvCdecl)])]
    public static int Error(byte* into, int room) => Write(_error ?? "", into, room);

    [UnmanagedCallersOnly(EntryPoint = "rf_end", CallConvs = [typeof(CallConvCdecl)])]
    public static int End(int fight) { lock (Gate) return Sessions.Remove(fight) ? 0 : -1; }
}
