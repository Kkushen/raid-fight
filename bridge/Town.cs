using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using RaidFight.Sim;

namespace RaidFight.Bridge;

// The town: levels, talents, quests, the merchant and the roster. The same structs as in GuildRules.h, which also says what the fields mean.

[StructLayout(LayoutKind.Sequential)]
public struct RfTown { public int Name, Gold, Raiders, MostRaiders, InParty, PartySize, CanSwap, Warning; public float BestCall; public int InRaid, RaidSize, RaidWarning; public float RaidBestCall; public int Hall, HallName, NextHall, NextPrice, NextNeeds, NextRoom, NextRaid, NextGroups, Groups, Leaders, MostLeaders, Reached, CanMakeOwn, Drafting, HallTour; }

[StructLayout(LayoutKind.Sequential)]
public struct RfReport { public int Won, First, Gold, QuestGold, Sold, Xp, Quests, LevelUps; public float Seconds, BossLeft; public int Shared, Bounty, Others, ManagerLevel; }

[StructLayout(LayoutKind.Sequential)]
public struct RfStat { public int Id, Name, Value, Means, Now, Habit, DrillPrice, AfterDrill; }

[StructLayout(LayoutKind.Sequential)]
public struct RfSkill { public int Id, Name, School, Rank, MostRanks, CanTrain, Text, Next; }

[StructLayout(LayoutKind.Sequential)]
public struct RfPick { public int Id, Name, Text, Row, Chosen, Open, OpensAt; }

[StructLayout(LayoutKind.Sequential)]
public struct RfQuest { public int Id, Name, Text, Gold, Counts, Done, Goal; }

[StructLayout(LayoutKind.Sequential)]
public struct RfOffer { public int Id, Name, Text, Price, Bought; }

[StructLayout(LayoutKind.Sequential)]
public struct RfLeader { public int Id, Name, Temper, Text, Fee, Share, Hired, Comes, Best, Blind; public float Attention, Late, Off, Cool; public int Level, Xp, XpNext, Undecided, Group, Booking, FightsLeft, Guest; }

public static unsafe partial class Exports
{
    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leaders", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaders(RfLeader* into, int room)
    {
        try
        {
            int n = 0;
            foreach (CoLead l in Ours.Staff.OrderByDescending(l => l.Group == 1).Concat(Ours.LeadersForHire))
            {
                if (n >= room) break;
                bool ours = Ours.Staff.Contains(l);
                into[n++] = new RfLeader
                {
                    Id = Number(l.Id), Name = Number(l.Name), Temper = Number(l.Temper), Text = Number(l.Text), Fee = l.Fee, Share = l.Share, Booking = l.Booking, FightsLeft = l.FightsLeft, Guest = l.Guest ? 1 : 0, Hired = ours ? 1 : 0, Comes = l.Group == 1 ? 1 : 0, Group = l.Group,
                    Best = (int)l.Leads.Best, Blind = (int)l.Leads.Blind, Attention = l.Leads.Attention, Late = l.Leads.Late, Off = l.Leads.Off, Cool = l.Leads.Cool,
                    Level = l.Level, Xp = Prices.LevelAt(l.Xp).Into, XpNext = l.Level < Prices.MostLevels ? Prices.XpNeeded : 0, Undecided = ours ? l.Undecided : 0,
                };
            }
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_hire", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderHire(byte* leader)
    {
        try { return Did(Ours.HireLeader(Read(leader))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_book", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderBook(byte* leader)
    {
        try { return Did(Ours.HireLeader(Read(leader), guest: true)); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_visit", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildVisit(int station)
    {
        try { return Did(Ours.VisitStation(station)); }
        catch (Exception e) { return Fail(e); }
    }

    private static CoLead Leading(byte* id)
    {
        string who = Read(id);
        return Ours.Staff.Find(l => l.Id == who) ?? Ours.LeadersForHire.Find(l => l.Id == who) ?? throw new ArgumentException($"No co-leader called \"{who}\".");
    }

    private static RfStat Line(StatLine l) =>
        new() { Id = Number(l.Id), Name = Number(l.Name), Value = Number(l.Value), Means = Number(l.Means), Now = Number(l.Now), Habit = l.Habit ? 1 : 0, DrillPrice = l.DrillPrice, AfterDrill = Number(l.AfterDrill) };

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_stats", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderStats(byte* leader, RfStat* into, int room)
    {
        try
        {
            int n = 0;
            foreach (StatLine l in Leading(leader).Sheet(Ours)) if (n < room) into[n++] = Line(l);
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_leader_talents", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLeaderTalents(byte* leader, RfPick* into, int room)
    {
        try
        {
            CoLead who = Leading(leader);
            int n = 0;
            for (int row = 0; row < CoLead.Tree.Length; row++)
                foreach (LeadTalent t in CoLead.Tree[row])
                    if (n < room) into[n++] = new RfPick { Id = Number(t.Id), Name = Number(t.Name), Text = Number(t.Text), Row = row, Chosen = who.Talents.Contains(t.Id) ? 1 : 0, Open = row < who.OpenRows ? 1 : 0, OpensAt = Prices.RowsOpenAt(CoLead.Tree.Length)[row] };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    /// <summary>Saves if something changed. Answers 1 or 0.</summary>
    private static int Did(bool changed)
    {
        if (changed) SaveGuild();
        return changed ? 1 : 0;
    }

    private static int Fill(IEnumerable<Quest> quests, RfQuest* into, int room, bool done = false)
    {
        int n = 0;
        foreach (Quest q in quests) if (n < room) into[n++] = new RfQuest { Id = Number(q.Id), Name = Number(q.Name), Text = Number(q.Text), Gold = done ? q.Gold : Ours.RewardOf(q), Counts = q.Counts ? 1 : 0, Done = q.Done, Goal = q.Goal };
        return n;
    }

    private static Member Anybody(byte* id) => Ours.Find(Read(id)) ?? Ours.Rival?.Find(Read(id)) ?? Applying(id);
    private static Member Applying(byte* id) => Ours.Applicants.Find(a => a.Id == Read(id)) ?? throw new ArgumentException($"Nobody called \"{Read(id)}\" is looking for a guild.");

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_town", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildTown(RfTown* into)
    {
        try
        {
            Guild g = Ours;
            *into = new RfTown
            {
                Name = Number(g.Name), Gold = g.Gold, Raiders = g.Members.Count, MostRaiders = g.MostRaiders, InParty = g.Party.Count(), PartySize = Guild.PartySize,
                CanSwap = g.Swapped ? 0 : 1, Warning = Number(g.Warning), BestCall = Habits.BestCall([.. g.Party.Select(m => m.Def.Personality)]),
                InRaid = g.Raid.Count(), RaidSize = g.RaidSize, RaidWarning = Number(g.RaidWarning), RaidBestCall = g.Raid.Any() ? Habits.BestCall([.. g.Raid.Select(m => m.Def.Personality)]) : 0f,
                Hall = g.Home, HallName = Number(g.Hall.Name), NextHall = Number(g.NextHall?.Name), NextPrice = g.NextHall?.Price ?? 0, NextNeeds = Number(g.HallNeeds), NextRoom = g.NextHall is Hall next ? next.Room + g.MostRaiders - g.Hall.Room : 0, NextRaid = g.NextHall?.RaidSize ?? 0,
                NextGroups = g.NextHall?.Groups ?? 0, Groups = g.Groups, Leaders = g.Staff.Count, MostLeaders = g.MostLeaders, Reached = g.Reached, CanMakeOwn = g.Own is null ? 1 : 0, Drafting = g.Drafting ? 1 : 0, HallTour = g.HallTour,
            };
            return 0;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_rename", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildRename(byte* name)
    {
        try
        {
            string value = Read(name).Trim();
            if (value.Length is < 1 or > 24 || !value.Any(char.IsLetter) || value.Any(char.IsControl)) return 0;
            Ours.Name = value;
            return Did(true);
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_grow", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildGrow()
    {
        try { return Did(Ours.Grow()); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_raid_pick", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildRaidPick(byte* member, int comes)
    {
        try { return Did(Ours.PickForRaid(Who(member), comes != 0)); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_raid_fill", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildRaidFill()
    {
        try
        {
            Ours.FillRaid();
            return Did(Ours.RaidSize > 0);
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_report", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildReport(RfReport* into, RfQuest* quests, int room)
    {
        try
        {
            if (_report is not PullReport r) return 0;
            *into = new RfReport
            {
                Won = r.Won ? 1 : 0, First = r.FirstKill ? 1 : 0, Gold = r.Gold, QuestGold = r.Quests.Sum(q => q.Gold), Sold = r.Sold, Xp = r.Xp,
                Quests = Fill(r.Quests, quests, room, done: true), LevelUps = Number(string.Join(',', r.LevelUps.Select(m => m.Id))), Shared = r.Shared, Seconds = r.Seconds, BossLeft = r.BossHealthLeft, Bounty = r.Bounty, Others = r.Others.Count, ManagerLevel = r.ManagerLevel,
            };
            return 1;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_stats", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildStats(byte* member, RfStat* into, int room)
    {
        try
        {
            int n = 0;
            foreach (StatLine l in Sheet.Of(Anybody(member), Ours.Rival?.Find(Read(member)) is null ? Ours : Ours.Rival)) if (n < room) into[n++] = Line(l);
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_skills", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildSkills(byte* member, RfSkill* into, int room)
    {
        try { return FillSkills(Anybody(member), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_own_skills", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOwnSkills(byte* cls, byte* trait, RfSkill* into, int room)
    {
        try { return FillSkills(Guild.Newborn(Playable(cls), "", Read(trait), new()), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    private static int FillSkills(Member m, RfSkill* into, int room)
    {
        ClassDef cls = Classes.Get(m.Def.Class);
        int n = 0;
        foreach (SpellDef s in Guild.Kit(m))
        {
            if (n >= room) break;
            int rank = m.Ranks.GetValueOrDefault(s.Id);
            bool more = Skills.CanTrain(s) && rank < Skills.MostRanks;
            into[n++] = new RfSkill
            {
                Id = Number(s.Id), Name = Number(s.Name), School = (int)s.School, Rank = rank, MostRanks = Skills.CanTrain(s) ? Skills.MostRanks : 0, CanTrain = more && Guild.PointsOf(m) > 0 ? 1 : 0,
                Text = Number(Skills.Describe(Skills.Trained(s, rank), cls, m.Power)), Next = Number(more ? Skills.Describe(Skills.Trained(s, rank + 1), cls, m.Power) : ""),
            };
        }
        // Interrupt is a shared action outside the rotation and has no ranks.
        if (m.Role != Role.Healer && n < room)
        {
            bool fast = ((cls.Quirks | Loot.Effects(m)) & Quirk.QuickKick) != 0;
            string range = fast || m.Role == Role.Ranged ? "27 m" : "Melee range";
            into[n++] = new RfSkill
            {
                Id = Number("interrupt"), Name = Number("Interrupt"), School = (int)School.Physical,
                Text = Number($"Stops an interruptible cast. {range}. {(fast ? 7 : 14)} s cooldown."),
            };
        }
        return n;
    }

    private static string TalentText(Member m, TalentDef talent)
    {
        foreach (Habit habit in talent.Perks.OfType<Habit>())
            if (habit.Quirk != Quirk.CheatDeath && (Loot.Effects(m) & habit.Quirk) != 0)
                return talent.Text + " Already active from gear or a trait. Does not stack.";
        return talent.Text;
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_talents", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildTalents(byte* member, RfPick* into, int room)
    {
        try { return FillTalents(Anybody(member), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_own_talents", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildOwnTalents(byte* cls, byte* trait, RfPick* into, int room)
    {
        try { return FillTalents(Guild.Newborn(Playable(cls), "", Read(trait), new()), into, room); }
        catch (Exception e) { return Fail(e); }
    }

    private static int FillTalents(Member m, RfPick* into, int room)
    {
        int n = 0, row = 0, level = Guild.LevelOf(m);
        TalentDef[][] tree = Classes.Get(m.Def.Class).Tree;
        foreach (TalentDef[] choices in tree)
        {
            int at = Prices.RowsOpenAt(tree.Length)[row];
            foreach (TalentDef t in choices)
                if (n < room) into[n++] = new RfPick { Id = Number(t.Id), Name = Number(t.Name), Text = Number(TalentText(m, t)), Row = row, Chosen = m.Def.Talents.Contains(t.Id) ? 1 : 0, Open = level >= at ? 1 : 0, OpensAt = at };
            row++;
        }
        return n;
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_learn", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildLearn(byte* member, byte* talent)
    {
        try
        {
            Member m = Who(member);
            string id = Read(talent);
            int row = Array.FindIndex(Classes.Get(m.Def.Class).Tree, r => r.Any(t => t.Id == id));
            if (row < 0) throw new ArgumentException($"{m.Name} cannot learn \"{id}\".");
            bool had = m.Def.Talents.Contains(id);
            Ours.Learn(m, row, id);
            return Did(had != m.Def.Talents.Contains(id));
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_shop", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildShop(RfOffer* into, int room)
    {
        try
        {
            int n = 0;
            foreach (Offer o in Guild.Offers) if (n < room) into[n++] = new RfOffer { Id = Number(o.Id), Name = Number(o.Name), Text = Number(o.Text), Price = Ours.PriceOf(o), Bought = Ours.Supplies.Contains(o.Id) ? 1 : 0 };
            return n;
        }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_train", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildTrain(byte* member, byte* spell)
    {
        try { return Did(Ours.Train(Who(member), Read(spell))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_unlearn", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildUnlearn(byte* member)
    {
        try { Guild.Unlearn(Who(member)); return Did(true); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_drill", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildDrill(byte* member, byte* habit)
    {
        try { return Did(Ours.Drill(Who(member), Read(habit))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_shelf", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildShelf(RfItem* into, int room)
    {
        try { return Fill(Ours.Shelf, into, room, forSale: true); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_buy", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildBuy(byte* what)
    {
        try { return Did(Ours.Buy(Read(what))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_sell", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildSell(byte* item)
    {
        try { int gold = Ours.Sell(InChest(item)); SaveGuild(); return gold; }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_quests", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildQuests(RfQuest* into, int room)
    {
        try { return Fill(Ours.Quests, into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_swap", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildSwap(byte* quest)
    {
        try { return Did(Ours.SwapQuest(Read(quest))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_pick", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildPick(byte* member, int comes)
    {
        try { return Did(Ours.Pick(Who(member), comes != 0)); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_recruits", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildRecruits(RfMember* into, int room)
    {
        try { return Fill(Ours.Applicants, into, room); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_hire", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildHire(byte* recruit)
    {
        try { return Did(Ours.HireOne(Applying(recruit))); }
        catch (Exception e) { return Fail(e); }
    }

    [UnmanagedCallersOnly(EntryPoint = "rf_guild_dismiss", CallConvs = [typeof(CallConvCdecl)])]
    public static int GuildDismiss(byte* member)
    {
        try { return Did(Ours.LetGo(Who(member))); }
        catch (Exception e) { return Fail(e); }
    }
}
