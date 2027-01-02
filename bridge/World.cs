using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// The pool of raiders and the rival guild. The same structs as in GuildRules.h, which also says what the fields mean.

[StructLayout(LayoutKind.Sequential)]
public struct RfPool { public int Free, Tanks, Healers, Melee, Ranged, Seeks; }

[StructLayout(LayoutKind.Sequential)]
public struct RfRival { public int Name, Motto, Leader, LeaderLevel, Raiders, Bosses, OurBosses, TheirBosses, OurFirsts, TheirFirsts, OurPower, TheirPower; public float OurLevel, TheirLevel; public int Hall, RaidSize; }

[StructLayout(LayoutKind.Sequential)]
public struct RfRung { public int Boss, Name, Difficulty, OurWins, TheirWins; public float OurBest, TheirBest; public int First, IsRaid, Locked, Stage, Pays, Gold, Bounty, Place, Size, Power; }

[StructLayout(LayoutKind.Sequential)]
public struct RfRound { public int Ours, Theirs, Boss, Name, Difficulty, Won; public float Left; public int Round, OurBoss, OurWin; public float OurLeft; }

[StructLayout(LayoutKind.Sequential)]
public struct RfNews { public int Kind, Text; }

public static unsafe partial class Exports
{
    private static Guild Theirs => Ours.Rival ?? throw new InvalidOperationException("There is no rival guild.");

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_pool", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildPool(RfPool* into)
    {
        try
        {
            int Of(Role role) => Ours.Pool.Count(m => m.Role == role);
            *into = new RfPool { Free = Ours.Pool.Count, Tanks = Of(Role.Tank), Healers = Of(Role.Healer), Melee = Of(Role.Melee), Ranged = Of(Role.Ranged), Seeks = Ours.Seeks is Role wish ? (int)wish : -1 };
            return 0;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_seek", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildSeek(int role)
    {
        try
        {
            if (role != -1 && !Enum.IsDefined((Role)role)) throw new ArgumentException($"There is no role {role}.");
            Role? wish = role == -1 ? null : (Role)role;
            bool changed = Ours.Seeks != wish;
            Ours.Seeks = wish;
            return Did(changed);
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_rival", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildRival(RfRival* into)
    {
        try
        {
            Guild us = Ours, them = Theirs;
            static float Level(Guild g) => (float)g.Party.Select(m => (double)Guild.LevelOf(m)).DefaultIfEmpty(0).Average();
            static int Power(Guild g) => (int)Math.Round(g.Party.Select(m => (double)Percent(m)).DefaultIfEmpty(0).Average());
            int Firsts(bool ours) => Guild.Ladder.Count(e => us.WeWereFirst.TryGetValue(Guild.KeyOf(e), out bool first) && first == ours);
            *into = new RfRival
            {
                Name = Number(them.Name), Motto = Number(them.Motto), Leader = Number(them.CoLeader?.Name), LeaderLevel = them.CoLeader?.Level ?? 0, Raiders = them.Members.Count,
                Bosses = Guild.Ladder.Length, OurBosses = us.Beaten, TheirBosses = them.Beaten, OurFirsts = Firsts(true), TheirFirsts = Firsts(false),
                OurPower = Power(us), TheirPower = Power(them), OurLevel = Level(us), TheirLevel = Level(them), Hall = Number(them.Hall.Name), RaidSize = them.RaidSize,
            };
            return 0;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_rival_members", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildRivalMembers(RfMember* into, int room)
    {
        try { return Fill(Theirs.Members.OrderByDescending(m => m.InParty), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_ladder", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLadder(RfRung* into, int room)
    {
        try
        {
            Guild us = Ours, them = Theirs;
            int n = 0;
            foreach (EncounterDef e in Guild.Ladder)
            {
                if (n >= room) break;
                string key = Guild.KeyOf(e);
                int stage = Loot.LevelOf(e);
                (int gold, int bounty) = us.Pays(e);
                float Best(Guild g) => g.Kills.ContainsKey(key) ? 0f : g.Best.GetValueOrDefault(key, 1f);
                into[n++] = new RfRung
                {
                    Boss = Number(e.Id), Name = Number(e.Name), Difficulty = (int)e.Difficulty, OurWins = us.Kills.GetValueOrDefault(key), TheirWins = them.Kills.GetValueOrDefault(key),
                    OurBest = Best(us), TheirBest = Best(them), First = us.WeWereFirst.TryGetValue(key, out bool ours) ? ours ? 1 : 2 : 0, IsRaid = Guild.IsRaid(e) ? 1 : 0, Locked = Number(us.Locked(e)),
                    Stage = stage, Pays = (int)(100f * us.Worth(e)), Gold = gold, Bounty = bounty,
                    Place = Number(Place(e).Name), Size = Place(e).Size, Power = 10 * (stage - 1),
                };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    private static Stage Place(EncounterDef boss) => Stages.All[Stages.Of(boss) - 1];

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_rounds", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildRounds(RfRound* into, int room)
    {
        try
        {
            int n = 0;
            int start = Math.Max(0, Ours.Rounds.Count - Math.Max(0, room));
            foreach (RaceStep r in Ours.Rounds.Skip(start))
                into[n++] = new RfRound
                {
                    Ours = r.Ours, Theirs = r.Theirs, Boss = Number(r.Boss), Name = Number(Encounters.Get(r.Boss).Name),
                    Difficulty = (int)r.Difficulty, Won = r.Won ? 1 : 0, Left = r.Left,
                    Round = ++start, OurBoss = Number(r.OurBoss), OurWin = r.OurWin ? 1 : 0, OurLeft = r.OurLeft,
                };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_news", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildNews(RfNews* into, int room)
    {
        try
        {
            int n = 0;
            foreach (News one in Ours.Log) if (n < room) into[n++] = new RfNews { Kind = (int)one.Kind, Text = Number(one.Text) };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_ending", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildEnding(RfNews* into, int room, int anyway)
    {
        try
        {
            int n = 0;
            if (anyway != 0 || Ours.EndWaits) foreach (string part in Ours.Ending()) if (n < room) into[n++] = new RfNews { Text = Number(part) };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_end_read", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildEndRead()
    {
        try { return Did(Ours.ReadTheEnd()); }
        catch (Exception e) { return Fail(e); }
    }
}
