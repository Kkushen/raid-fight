using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

[StructLayout(LayoutKind.Sequential)]
public struct RfPast { public int Name, Class, Index, Won, Hits, Crits, Casts; public float Seconds, Amount, Wasted, Largest; }

[StructLayout(LayoutKind.Sequential)]
public struct RfReview { public int Target, Effect, Healer, Result; public float At, Delay; }

public static unsafe partial class Exports
{
    [UnmanagedCallersOnly(EntryPoint = "rf_review", CallConvs = [typeof(CallConvCdecl)])]
    public static int Review(int fight, int pull, RfReview* into, int room)
    {
        try
        {
            var events = pull < 0 ? Get(fight).Fight.DispelLog : Ours.History[pull].Review;
            if (room == 0) return events.Count;
            int n = 0;
            foreach (var e in events)
            {
                if (n >= room) break;
                into[n++] = new() { Target = Number(e.Target), Effect = Number(e.Effect), Healer = Number(e.Healer),
                    Result = (int)e.Result, At = e.At, Delay = e.Delay };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_history", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildHistory(int pull, int kind, int who, RfPast* into, int room)
    {
        try
        {
            var fights = Ours.History;
            int n = 0;
            if (pull < 0)
            {
                foreach (PastFight f in fights)
                    if (n < room) into[n++] = new() { Name = Number(f.Boss), Won = f.Won ? 1 : 0, Seconds = f.Seconds };
                return n;
            }
            if (pull >= fights.Count) return 0;
            var team = fights[pull].Team;
            if (who < 0)
            {
                foreach (var member in team.Select((r, i) => new { r.Name, r.Class, Index = i, Total = r.Abilities.Where(a => (int)a.Kind == kind).Sum(a => a.Amount) }).OrderByDescending(r => r.Total))
                    if (n < room) into[n++] = new() { Name = Number(member.Name), Class = Number(member.Class), Index = member.Index, Amount = member.Total };
                return n;
            }
            if (who >= team.Count) return 0;
            foreach (PastAbility a in team[who].Abilities)
                if ((int)a.Kind == kind && n < room) into[n++] = new() { Name = Number(a.Ability), Hits = a.Hits, Crits = a.Crits, Casts = a.Casts, Amount = a.Amount, Wasted = a.Wasted, Largest = a.Largest };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }
}
