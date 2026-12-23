using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// The same structs as in PracticeRules.h, which also says what the fields mean.

[StructLayout(LayoutKind.Sequential)]
public struct RfClass { public int Id, Name, Role, Text; }

[StructLayout(LayoutKind.Sequential)]
public struct RfTalent { public int Id, Name, Text, Row; }

[StructLayout(LayoutKind.Sequential)]
public struct RfAction { public int Id, Name, School, Heals; public float CastTime, Cooldown, Cost, Amount; }

[StructLayout(LayoutKind.Sequential)]
public unsafe struct RfMeasured { public float Damage, Healing; public int Count; public fixed int Names[12]; public fixed float Amounts[12]; public fixed float Uses[12]; }

public static unsafe partial class Exports
{
    private static string[] ReadList(byte* text) => Read(text).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    [UnmanagedCallersOnly(EntryPoint = "rf_classes", CallConvs = [typeof(CallConvCdecl)])]
    public static int ClassList(RfClass* into, int room)
    {
        try
        {
            int n = 0;
            foreach (ClassDef c in Classes.All) if (n < room) into[n++] = new RfClass { Id = Number(c.Id), Name = Number(c.Name), Role = (int)c.Role, Text = Number(c.Text) };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_talents", CallConvs = [typeof(CallConvCdecl)])]
    public static int TalentList(byte* cls, RfTalent* into, int room)
    {
        try
        {
            int n = 0, row = 0;
            foreach (TalentDef[] choices in Classes.Get(Read(cls)).Tree)
            {
                foreach (TalentDef t in choices) if (n < room) into[n++] = new RfTalent { Id = Number(t.Id), Name = Number(t.Name), Text = Number(t.Text), Row = row };
                row++;
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_practice", CallConvs = [typeof(CallConvCdecl)])]
    public static int BeginPractice(byte* cls, byte* talents, int targets, int seed)
    {
        try
        {
            Fight fight = Practice.Begin(Read(cls), ReadList(talents), targets, seed);
            lock (Gate) { Sessions[++_next] = new Session(fight, new Leader(seed)); return _next; }
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_actions", CallConvs = [typeof(CallConvCdecl)])]
    public static int Actions(int fight, RfAction* into, int room)
    {
        try
        {
            Raider r = Get(fight).Fight.Raiders[0];
            int n = 0;
            foreach (SpellDef s in r.Kit) if (n < room) into[n++] = new RfAction { Id = Number(s.Id), Name = Number(s.Name), School = (int)s.School, Heals = s.IsHeal ? 1 : 0, CastTime = s.CastTime, Cooldown = s.Cooldown, Cost = s.Cost, Amount = s.Amount };
            string[] rest = [r.Class.Defence, "Interrupt", "Taunt"];
            for (int i = 0; i < Fight.ActionsOf(r) - r.Kit.Count; i++) if (n < room) into[n++] = new RfAction { Name = Number(rest[i]) };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_perform", CallConvs = [typeof(CallConvCdecl)])]
    public static int Perform(int fight, int action, int again)
    {
        try { Get(fight).Fight.Perform(action, again != 0); return 0; }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_rotate", CallConvs = [typeof(CallConvCdecl)])]
    public static int Rotate(int fight, int on)
    {
        try { Get(fight).Fight.Rotates = on != 0; return 0; }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_measure", CallConvs = [typeof(CallConvCdecl)])]
    public static int Measure(byte* cls, byte* talents, int targets, RfMeasured* into)
    {
        try
        {
            Measurement m = Practice.Measure(Read(cls), ReadList(talents), targets);
            *into = new RfMeasured { Damage = m.Damage, Healing = m.Healing, Count = Math.Min(12, m.Parts.Count) };
            for (int i = 0; i < into->Count; i++) (into->Names[i], into->Amounts[i], into->Uses[i]) = (Number(m.Parts[i].Name), m.Parts[i].Amount, m.Parts[i].Uses);
            return 0;
        }
        catch (Exception e) { return Fail(e); }
    }
}
