using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// The raider the player makes. GuildRules.h says what the functions do.

public static unsafe partial class Exports
{
    [UnmanagedCallersOnly(EntryPoint = "rf_guild_draft", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildDraft(int picks)
    {
        try { return Did(Ours.Draft(picks)); }
        catch (Exception e) { return Fail(e); }
    }

    private static ClassDef Playable(byte* cls) => Array.Find(Classes.All, c => c.Id == Read(cls)) ?? throw new ArgumentException($"There is no class \"{Read(cls)}\".");

    private static Dictionary<string, int> Gifts(int* points)
    {
        var gifts = new Dictionary<string, int>();
        for (int i = 0; i < Guild.GiftHabits.Length; i++) if (points[i] != 0) gifts[Guild.GiftHabits[i]] = points[i];
        return gifts;
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_own_traits", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOwnTraits(byte* cls, RfTalent* into, int room)
    {
        try
        {
            int n = 0;
            foreach (Trait t in Guild.TraitsFor(Playable(cls))) if (n < room) into[n++] = new RfTalent { Id = Number(t.Id), Name = Number(t.Name), Text = Number(t.Text) };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_own_stats", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOwnStats(byte* cls, int* points, RfStat* into, int room)
    {
        try
        {
            List<StatLine> sheet = Sheet.Of(Guild.Newborn(Playable(cls), "", "", Gifts(points)));
            int n = 0;
            foreach (string habit in Guild.GiftHabits) if (n < room) into[n++] = Line(sheet.First(l => l.Id == habit) with { DrillPrice = 0, AfterDrill = "" });
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_own_problem", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOwnProblem(byte* name, byte* cls, int outfit)
    {
        try { return Number(Ours.OwnProblem(Read(name), Playable(cls).Id, outfit, Ours.OpeningParty)); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_own_make", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOwnMake(byte* name, byte* cls, byte* trait, int outfit, int* points)
    {
        try { return Did(Ours.MakeOwn(Read(name), Playable(cls).Id, Read(trait), outfit, Gifts(points), Ours.OpeningParty)); }
        catch (Exception e) { return Fail(e); }
    }
}
