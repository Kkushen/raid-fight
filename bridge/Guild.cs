using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// The same structs as in GuildRules.h, which also says what the fields mean.

[StructLayout(LayoutKind.Sequential)]
public struct RfMember { public int Id, Name, Class, Role, Main, Power, Crit, Stamina, Spirit, Kills, Deaths; public float Mood; public int Level, Xp, XpNeeded, Points, Undecided, InParty, Fee, Temper, Outfit, Trait, TraitText, InRaid, Group, Haste, Tier, TierName, Rotation, Footwork, Stays, Own, TrinketText, GearTenths, GearGuide; }

[StructLayout(LayoutKind.Sequential)]
public struct RfItem { public int Id, Name, Slot, Quality, Main, Power, Crit, Stamina, Spirit, Haste, Text, From, Kind, Look, Price, Level, Armour; }

[StructLayout(LayoutKind.Sequential)]
public struct RfGain { public int Member, CanWear, Gain, Power, Crit, Stamina, Spirit, Haste, Trade, Armour; public float Damage, Healing, Survival; }

[StructLayout(LayoutKind.Sequential)]
public struct RfSave { public int Name, Own, Raiders, Level, Gold, Bosses, Hall; }

/// <summary>The guild between fights. One at a time, saved whenever it changes.</summary>
public static unsafe partial class Exports
{
    private static readonly HashSet<int> Unbooked = []; // fights of the guild that have not been booked yet
    private static Guild? _guild;
    private static string _path = "";
    private static PullReport? _report;             // of the last fight, until the next one or another guild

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
            _report = null;
            SaveGuild();
            return damaged ? 2 : found is null ? 0 : 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_peek", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildPeek(byte* path, RfSave* into)
    {
        try
        {
            Guild g = Guild.Load(File.ReadAllText(Path.GetFullPath(Read(path))));
            *into = new RfSave
            {
                Name = Number(g.Name), Own = Number(g.Own?.Name), Raiders = g.Members.Count, Level = g.Members.Select(Guild.LevelOf).DefaultIfEmpty(1).Max(),
                Gold = g.Gold, Bosses = g.Beaten, Hall = Number(g.Hall.Name),
            };
            return 1;
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidDataException) { return 0; }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_fight", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildFight(byte* boss, int difficulty, int seed, int waits)
    {
        try
        {
            EncounterDef encounter = Encounters.Get(Read(boss));
            if (!Enum.IsDefined((Difficulty)difficulty)) throw new ArgumentException($"There is no difficulty {difficulty}.");
            Fight fight = Ours.Begin(encounter.At((Difficulty)difficulty), seed, waits != 0);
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
            _report = Ours.Finish(s.Fight);
            Ours.Remember(s.Fight);
            SaveGuild();
            return Fill(_report.Drops, into, room);
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_members", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildMembers(RfMember* into, int room)
    {
        try
        {
            return Fill(Ours.Members, into, room);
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
        try { return Fill(Anybody(member).Gear.OrderBy(i => i.Slot), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_path", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildPath(byte* member, RfItem* into, int room)
    {
        try { return Fill(Loot.IntroGear(Anybody(member).Wears), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_gains", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildGains(byte* item, RfGain* into, int room)
    {
        try
        {
            Item offered = InChestOrShelf(item);
            int n = 0;
            foreach (Member m in Ours.Members)
            {
                if (n >= room) break;
                var gain = new RfGain { Member = Number(m.Id) };
                if (offered.Suits(m.Wears))
                {
                    Item? old = m.Worn(offered.Slot);
                    int Delta(Bonus b) => Loot.StatChange(m, offered, old, b);
                    gain.CanWear = 1;
                    gain.Gain = m.Gain(offered);
                    gain.Power = offered.Might - (old?.Might ?? 0);
                    gain.Armour = offered.Armour - (old?.Armour ?? 0);
                    (float output, gain.Survival) = Loot.Change(m, offered);
                    if (m.Role == Role.Healer) gain.Healing = output; else gain.Damage = output;
                    gain.Trade = Number(Loot.Trade(m, offered));
                    gain.Haste = Delta(Bonus.Haste);
                    (gain.Crit, gain.Stamina, gain.Spirit) = (Delta(Bonus.Crit), Delta(Bonus.Stamina), Delta(Bonus.Spirit));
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
            if (!given.Suits(to.Wears)) return 0;
            Ours.Award(given, to);
            SaveGuild();
            return 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_share", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildShare()
    {
        try { int given = Ours.ShareEvenly(); SaveGuild(); return given; }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_undo", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildUndo(int really)
    {
        try
        {
            if (really == 0) return Ours.CanTakeBack ? 1 : 0;
            if (!Ours.TakeBack()) return 0;
            SaveGuild();
            return 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_undo_item", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildUndoItem(byte* item, int really)
    {
        try
        {
            string id = Read(item);
            if (really == 0) return Number(Ours.AwardedTo(id));
            if (!Ours.TakeBack(id)) return 0;
            SaveGuild();
            return 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_settle", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildSettle()
    {
        try { Ours.Settled(); return 1; }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_buy_for", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildBuyFor(byte* item, byte* member)
    {
        try { if (!Ours.BuyFor(Read(item), Who(member))) return 0; SaveGuild(); return 1; }
        catch (Exception e) { return Fail(e); }
    }

    private static Member Who(byte* id) => Ours.Find(Read(id)) ?? throw new ArgumentException($"Nobody called \"{Read(id)}\" is in the guild.");
    private static Item InChest(byte* id) => Ours.Unclaimed.Find(i => i.Id == Read(id)) ?? throw new ArgumentException($"There is no item \"{Read(id)}\" in the chest.");
    private static Item InChestOrShelf(byte* id) => Ours.Shelf.Find(i => i.Id == Read(id)) ?? InChest(id);
    private static int Percent(Member m) => (int)MathF.Round((m.Power - 1f) * 100f);
    private static int Percent(IEnumerable<Item> gear) => (int)MathF.Round((Loot.Power(gear) - 1f) * 100f);

    private static int Fill(IEnumerable<Member> members, RfMember* into, int room)
    {
        int n = 0;
        foreach (Member m in members)
        {
            if (n >= room) break;
            Stats s = m.AllStats;
            (int level, int xp) = Prices.LevelAt(m.Xp);
            into[n++] = new RfMember
            {
                Id = Number(m.Id), Name = Number(m.Name), Class = Number(m.Def.Class), Role = (int)m.Role, Main = (int)m.Main, Power = Percent(m),
                Crit = s.Crit, Stamina = s.Stamina, Spirit = s.Spirit, Haste = s.Haste, Kills = m.Kills, Deaths = m.Deaths, Mood = m.Mood,
                Level = level, Xp = level == Prices.MostLevels ? 0 : xp, XpNeeded = level == Prices.MostLevels ? 0 : Prices.XpNeeded, Points = Guild.PointsOf(m), Undecided = Ours.Undecided(m),
                InParty = m.InParty ? 1 : 0, InRaid = m.InRaid ? 1 : 0, Group = m.InParty ? 1 : m.Group, Fee = Ours.FeeOf(m), Temper = Number(m.Def.Temper), Trait = Number(m.Born?.Name), TraitText = Number(m.Born?.Text), Outfit = m.Outfit,
                Tier = Guild.TierOf(m.Def), TierName = Number(Guild.Tiers[Guild.TierOf(m.Def)]), Rotation = (int)MathF.Round(100f * m.Def.Personality.Rotation), Footwork = (int)MathF.Round(100f * m.Def.Personality.Footwork), Stays = m.Stays, Own = m.IsOwn ? 1 : 0,
                TrinketText = m.Worn(Slot.Trinket) is Item trinket ? Number(Loot.ItemEffect(trinket)) : 0, GearGuide = Number(Sheet.GearGuide(m)), GearTenths = (int)MathF.Round(m.GearLevel * 10),
            };
        }
        return n;
    }

    private static int Fill(IEnumerable<Item> items, RfItem* into, int room, bool forSale = false)
    {
        int n = 0;
        foreach (Item i in items)
        {
            if (n >= room) break;
            into[n++] = new RfItem
            {
                Id = Number(i.Id), Name = Number(i.Name), Slot = (int)i.Slot, Quality = (int)i.Quality, Main = (int)i.Main, Power = Percent([i]),
                Crit = i.Value(Bonus.Crit), Stamina = i.Value(Bonus.Stamina), Spirit = i.Value(Bonus.Spirit), Haste = i.Value(Bonus.Haste),
                Text = Number(Loot.ItemEffect(i)), From = Number(i.From),
                Kind = (int)i.Kind, Level = i.Level, Armour = i.Armour, Look = Number(Loot.Look(i)), Price = forSale ? Ours.PriceOf(i) : Ours.SellsFor(i),
            };
        }
        return n;
    }
}
