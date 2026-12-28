using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// The player's own level and talents. The same structs as in GuildRules.h, which also says what the fields mean.

[StructLayout(LayoutKind.Sequential)]
public struct RfManager { public int Level, Xp, XpNeeded, Points, Spent, CanSpend; }

[StructLayout(LayoutKind.Sequential)]
public struct RfManagerTalent { public int Id, Name, Text, Next, Branch, Row, Rank, MostRanks, Needs, Spent, RuledOut, CanLearn; }

public static unsafe partial class Exports
{
    [UnmanagedCallersOnly(EntryPoint = "rf_guild_manager", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildManager(RfManager* into)
    {
        try
        {
            Guild g = Ours;
            (int level, int xp) = Prices.LevelAt(g.ManagerXp);
            bool top = level == Prices.MostLevels;
            *into = new RfManager { Level = level, Xp = top ? 0 : xp, XpNeeded = top ? 0 : Prices.XpNeeded, Points = g.ManagerPoints, Spent = g.Learned.Count, CanSpend = ManagerTalents.All.Any(g.CanLearn) ? 1 : 0 };
            return 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_manager_talents", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildManagerTalents(RfManagerTalent* into, int room)
    {
        try
        {
            Guild g = Ours;
            int n = 0;
            foreach (ManagerTalent t in ManagerTalents.All)
            {
                if (n >= room) break;
                int rank = g.RankOf(t.Id);
                into[n++] = new RfManagerTalent
                {
                    Id = Number(t.Id), Name = Number(t.Name), Text = Number(t.Text(Math.Max(1, rank))), Next = rank > 0 && rank < t.Ranks ? Number(t.Text(rank + 1)) : 0,
                    Branch = (int)t.Branch, Row = t.Row, Rank = rank, MostRanks = t.Ranks, Needs = ManagerTalents.Needs(t), Spent = g.PointsIn(t.Branch),
                    RuledOut = g.RuledOut(t) ? 1 : 0, CanLearn = g.CanLearn(t) ? 1 : 0,
                };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_manager_learn", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildManagerLearn(byte* talent)
    {
        try
        {
            string id = Read(talent);
            if (ManagerTalents.Find(id) is null) throw new ArgumentException($"There is no talent \"{id}\" for a manager.");
            return Did(Ours.LearnAsManager(id));
        }
        catch (Exception e) { return Fail(e); }
    }
}
