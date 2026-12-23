using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// The same structs as in GuildRules.h, which also says what the fields mean.

[StructLayout(LayoutKind.Sequential)]
public struct RfMember { public int Id, Name, Class, Role, Main, Power, Crit, Toughness, Spirit, Kills, Deaths; public float Mood; }

[StructLayout(LayoutKind.Sequential)]
public struct RfItem { public int Id, Name, Slot, Quality, Main, Power, Bonus, Amount, Text, From; }

[StructLayout(LayoutKind.Sequential)]
public struct RfGain { public int Member, CanWear, Gain, Power, Crit, Toughness, Spirit; }

/// <summary>The guild between fights. One at a time, saved whenever it changes.</summary>
public static unsafe partial class Exports
{
    private static readonly HashSet<int> Unbooked = []; // fights of the guild that have not been booked yet
    private static Guild? _guild;
    private static string _path = "";

    private static Guild Ours => _guild ?? throw new InvalidOperationException("No guild is open. Call rf_guild_open first.");

    /// <summary>Written next to the old file first, so a crash halfway never costs a guild.</summary>
    private static void SaveGuild()
    {
        string next = _path + ".new";
        File.WriteAllText(next, Ours.Save());
        File.Move(next, _path, overwrite: true);
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_open", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOpen(byte* path)
    {
        try
        {
            string file = Path.GetFullPath(Read(path));
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            Guild? found = null;
            bool damaged = false;
            if (File.Exists(file))
            {
                string text = File.ReadAllText(file); // a file that cannot be read at all is an error, not a new guild
                try { found = Guild.Load(text); }
                catch (Exception e) when (e is System.Text.Json.JsonException or InvalidDataException)
                {
                    damaged = true;
                    File.Move(file, file + ".broken", overwrite: true);
                }
            }
            lock (Gate) Unbooked.Clear();
            (_guild, _path) = (found ?? Guild.FoundFive("The guild", Environment.TickCount), file);
            SaveGuild();
            return damaged ? 2 : found is null ? 0 : 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_fight", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildFight(byte* boss, int difficulty, int seed, int waits)
    {
        try
        {
            EncounterDef encounter = Encounters.Get(Read(boss));
            if (!Enum.IsDefined((Difficulty)difficulty)) throw new ArgumentException($"There is no difficulty {difficulty}.");
            var fight = new Fight(seed, encounter.At((Difficulty)difficulty), Ours.Members.Select(m => m.ForTheFight()), waits != 0);
            lock (Gate) { Sessions[++_next] = new Session(fight, new Leader(seed)); Unbooked.Add(_next); return _next; }
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_finish", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildFinish(int fight, RfItem* into, int room)
    {
        try
        {
            Session s = Get(fight);
            lock (Gate) if (!Unbooked.Remove(fight)) return 0;
            List<Item> drops = Ours.Finish(s.Fight).Drops;
            SaveGuild();
            return Fill(drops, into, room);
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_members", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildMembers(RfMember* into, int room)
    {
        try
        {
            int n = 0;
            foreach (Member m in Ours.Members)
            {
                if (n >= room) break;
                Stats s = m.Stats;
                into[n++] = new RfMember
                {
                    Id = Number(m.Id), Name = Number(m.Name), Class = Number(m.Def.Class), Role = (int)m.Role, Main = (int)m.Main, Power = Percent(m.Gear),
                    Crit = s.Crit, Toughness = s.Toughness, Spirit = s.Spirit, Kills = m.Kills, Deaths = m.Deaths, Mood = m.Mood,
                };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_chest", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildChest(RfItem* into, int room)
    {
        try { return Fill(Ours.Unclaimed.OrderByDescending(i => i.Level).ThenByDescending(i => i.Quality), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_worn", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildWorn(byte* member, RfItem* into, int room)
    {
        try { return Fill(Who(member).Gear.OrderBy(i => i.Slot), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_gains", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildGains(byte* item, RfGain* into, int room)
    {
        try
        {
            Item offered = InChest(item);
            int n = 0;
            foreach (Member m in Ours.Members)
            {
                if (n >= room) break;
                var gain = new RfGain { Member = Number(m.Id) };
                if (offered.Suits(m.Main))
                {
                    Item[] then = [.. m.Gear.Where(i => i.Slot != offered.Slot), offered];
                    Stats before = m.Stats, after = Loot.Bonuses(then);
                    (gain.CanWear, gain.Gain, gain.Power) = (1, m.Gain(offered), Percent(then) - Percent(m.Gear));
                    (gain.Crit, gain.Toughness, gain.Spirit) = (after.Crit - before.Crit, after.Toughness - before.Toughness, after.Spirit - before.Spirit);
                }
                into[n++] = gain;
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_give", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildGive(byte* item, byte* member)
    {
        try
        {
            Item given = InChest(item);
            Member to = Who(member);
            if (!given.Suits(to.Main)) return 0;
            Ours.Award(given, to);
            SaveGuild();
            return 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    private static Member Who(byte* id) => Ours.Find(Read(id)) ?? throw new ArgumentException($"Nobody called \"{Read(id)}\" is in the guild.");
    private static Item InChest(byte* id) => Ours.Unclaimed.Find(i => i.Id == Read(id)) ?? throw new ArgumentException($"There is no item \"{Read(id)}\" in the chest.");
    private static int Percent(IEnumerable<Item> gear) => (int)MathF.Round((Loot.Power(gear) - 1f) * 100f);

    private static int Fill(IEnumerable<Item> items, RfItem* into, int room)
    {
        int n = 0;
        foreach (Item i in items)
        {
            if (n >= room) break;
            into[n++] = new RfItem
            {
                Id = Number(i.Id), Name = Number(i.Name), Slot = (int)i.Slot, Quality = (int)i.Quality, Main = (int)i.Main, Power = Percent([i]),
                Bonus = (int)i.Bonus, Amount = i.Amount, Text = Number(Loot.Describe(i.Boon)), From = Number(i.From),
            };
        }
        return n;
    }
}
