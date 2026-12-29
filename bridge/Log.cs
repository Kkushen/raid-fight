using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

[StructLayout(LayoutKind.Sequential)]
public struct RfSum { public int Key, School, Hits, Criticals, Casts; public float Amount, Wasted, Largest, First, Last; }

// What everybody did, ability by ability, for the meter and for the page after a fight.
public static unsafe partial class Exports
{
    private static string? Whom(byte* who) => who is null || *who == 0 ? null : Read(who);

    /// <summary>Adds up the lines of the log between two moments of the fight, the largest first. Without who it is the whole raid.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_sums", CallConvs = [typeof(CallConvCdecl)])]
    public static int Sums(int fight, int kind, byte* who, int split, float from, float to, RfSum* into, int room)
    {
        try
        {
            if (!Enum.IsDefined((LogKind)kind) || !Enum.IsDefined((LogSplit)split)) throw new ArgumentException($"There is no list {kind} by {split}.");
            int n = 0;
            foreach (LogSum s in Get(fight).Fight.Sums((LogKind)kind, Whom(who), (LogSplit)split, from, to))
            {
                if (n >= room) break;
                into[n++] = new RfSum { Key = Number(s.Key), School = (int)s.School, Hits = s.Hits, Criticals = s.Criticals, Casts = s.Casts, Amount = s.Amount, Wasted = s.Wasted, Largest = s.Largest, First = s.First, Last = s.Last };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>How much there was in each second since the pull. Answers how many seconds were written.</summary>
    [UnmanagedCallersOnly(EntryPoint = "rf_flow", CallConvs = [typeof(CallConvCdecl)])]
    public static int Flow(int fight, int kind, byte* who, float* into, int room)
    {
        try
        {
            if (!Enum.IsDefined((LogKind)kind)) throw new ArgumentException($"There is no list {kind}.");
            float[] flow = Get(fight).Fight.Flow((LogKind)kind, Whom(who));
            int n = Math.Min(room, flow.Length);
            for (int i = 0; i < n; i++) into[i] = flow[i];
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }
}
