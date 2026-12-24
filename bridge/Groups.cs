using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// Several parties at once, their co-leaders, and what saves clicks. The same structs as in GuildRules.h, which also says what the fields mean.

[StructLayout(LayoutKind.Sequential)]
public struct RfGroup { public int Number, Members, Boss, Name, Stage, Chosen, Leader, LeaderName, Warning, Power; public float Level; }

[StructLayout(LayoutKind.Sequential)]
public struct RfOther { public int Group, Boss, Name, Won; public float Left; public int Gold, Shared, Xp, Items, LevelUps, Leader; }

public static unsafe partial class Exports
{
    [UnmanagedCallersOnly(EntryPoint = "rf_guild_groups", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildGroups(RfGroup* into, int room)
    {
        try
        {
            Guild g = Ours;
            int n = 0;
            for (int number = 1; number <= g.Groups && n < room; number++)
            {
                Member[] who = [.. g.GroupOf(number)];
                CoLead? leader = g.LeaderOf(number);
                EncounterDef? boss = number == 1 ? null : g.Goal(number);
                into[n++] = new RfGroup
                {
                    Number = number, Members = who.Length, Boss = Number(boss?.Id), Name = Number(boss?.Name), Stage = boss is null ? 0 : Stages.Of(boss), Chosen = g.Squads.Exists(s => s.Number == number && s.Boss != "") ? 1 : 0,
                    Leader = Number(leader?.Id), LeaderName = Number(leader?.Name), Warning = Number(g.GroupWarning(number)),
                    Power = (int)Math.Round(who.Select(m => (double)Percent(m)).DefaultIfEmpty(0).Average()), Level = (float)who.Select(m => (double)Guild.LevelOf(m)).DefaultIfEmpty(0).Average(),
                };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_assign", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildAssign(byte* member, int group)
    {
        try { return Did(Ours.Assign(Who(member), group)); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_fill", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildFill(int group)
    {
        try
        {
            if (group != 0) return Did(Ours.Fill(group));
            Ours.FillAll();
            return Did(true);
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_group_boss", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildGroupBoss(int group, byte* boss)
    {
        try
        {
            string id = Read(boss);
            return Did(Ours.Send(group, id == "" ? null : Encounters.Get(id)));
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_others", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOthers(RfOther* into, int room)
    {
        try
        {
            int n = 0;
            foreach (PullReport r in _report?.Others ?? [])
                if (n < room) into[n++] = new RfOther
                {
                    Group = r.Group, Boss = Number(r.Boss.Id), Name = Number(r.Boss.Name), Won = r.Won ? 1 : 0, Left = r.BossHealthLeft, Gold = r.Gold, Shared = r.Shared, Xp = r.Xp, Items = r.Drops.Count,
                    LevelUps = Number(string.Join(',', r.LevelUps.Select(m => m.Id))), Leader = Number(r.Leader),
                };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_lead", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderLead(byte* leader, int group)
    {
        try { return Did(Ours.Lead(Leading(leader), group)); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_train", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderTrain(byte* leader, byte* habit)
    {
        try { return Did(Ours.DrillLeader(Leading(leader), Read(habit))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_teach", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderTeach(byte* leader, byte* talent)
    {
        try { return Did(Ours.TeachLeader(Leading(leader), Read(talent))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_dismiss", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderDismiss(byte* leader)
    {
        try { return Did(Ours.LetGo(Leading(leader))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_lineup_keep", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLineupKeep(byte* boss)
    {
        try { return Did(Ours.Keep(Encounters.Get(Read(boss)))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_lineup_load", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLineupLoad(byte* boss)
    {
        try { return Did(Ours.Recall(Encounters.Get(Read(boss)))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_usual", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildUsual()
    {
        try { return Did(Ours.BuyTheUsual()); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_give_all", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildGiveAll()
    {
        try
        {
            int given = Ours.GiveAll();
            if (given > 0) SaveGuild();
            return given;
        }
        catch (Exception e) { return Fail(e); }
    }
}
