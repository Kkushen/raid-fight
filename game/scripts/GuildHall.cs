using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>Where a guild lives between fights: plan the raid night, look after people, hire, hand out loot, watch the race.</summary>
public partial class GuildHall(Main main, Guild guild, string tab, PullReport? report) : Screen
{
    private static readonly (string Id, string Label)[] Tabs = [("raid", "Raid night"), ("roster", "Raiders"), ("recruits", "Recruits"), ("loot", "Loot"), ("world", "The race")];
    private static readonly string[] SlotNames = ["Weapon", "Upper armour", "Lower armour", "Ring", "Trinket"];

    private readonly HashSet<string> _raid = new();
    private string _tab = tab;
    private PullReport? _report = report;
    private EncounterDef _boss = Encounters.All[0];
    private Member? _who;
    private Item? _item;
    private bool _firing;
    private (string Text, float Left) _toast = ("", 0);

    protected override void Open()
    {
        _boss = Guild.StepAt(Math.Min(guild.Progress, Guild.Steps - 1));
        if (_report is not null && !_report.Won) _boss = _report.Boss;
        Pick(guild.LastRaid.Count(id => guild.Find(id) is not null) is var n and > 0 ? n : guild.Members.Count >= 20 ? 20 : guild.Members.Count >= 10 ? 10 : 5, remembered: true);
        Go(_tab);
    }

    protected override void Back() => main.OpenTitle();

    private void Look(Member? m)
    {
        (_who, _firing) = (m, false);
        if (m is not null) Stand(m.ForTheFight());
    }

    private void Go(string to)
    {
        _tab = to;
        Look(to == "recruits" ? guild.Applicants.FirstOrDefault() : guild.Find(_who?.Id) ?? guild.Members.FirstOrDefault());
        if (to == "loot") _item = guild.Unclaimed.FirstOrDefault();
    }

    private void Pick(int size, bool remembered = false)
    {
        _raid.Clear();
        IEnumerable<string> who = remembered && guild.LastRaid.Count > 0 ? guild.LastRaid.Where(id => guild.Find(id) is not null) : guild.Suggest(size).Select(m => m.Id);
        foreach (string id in who) _raid.Add(id);
    }

    /// <summary>Does something to the guild and saves it.</summary>
    private void Act(Action what) { what(); Saves.Write(guild); }
    private void Toast(string text) => _toast = (text, 6f);

    // ---- frame -------------------------------------------------------------------------------------

    protected override void Draw(Vector2 v)
    {
        P.Text(new Vector2(48, 62), guild.Name, 38, Painter.Pale);
        float after = 48 + P.Width(guild.Name, 38) + 28;
        P.Text(new Vector2(after, 60), $"Week {guild.Week}     {guild.Gold} gold     wages {guild.Wages}     rank {guild.Rank} in the world     {guild.PullsLeft} pulls left", 19, guild.Gold < guild.Wages ? Bad : new Color(1, 1, 1, 0.8f));
        Button(new Rect2(v.X - 420, 28, 212, 48), "End the week", guild.PullsLeft == 0, () => { Act(guild.EndWeek); Pick(Math.Max(5, _raid.Count)); Go(_tab); });
        Button(new Rect2(v.X - 196, 28, 148, 48), "Menu", false, main.OpenTitle);
        for (int i = 0; i < Tabs.Length; i++)
        {
            (string id, string label) = Tabs[i];
            int count = id == "loot" ? guild.Unclaimed.Count : id == "recruits" ? guild.Applicants.Count : 0;
            Button(new Rect2(48 + i * 196, 92, 184, 46), count > 0 ? $"{label} ({count})" : label, _tab == id, () => Go(id), 19);
        }
        var body = new Rect2(48, 160, v.X - 96, v.Y - 200);
        switch (_tab)
        {
            case "roster": Roster(body); break;
            case "recruits": Recruits(body); break;
            case "loot": LootCouncil(body); break;
            case "world": World(body); break;
            default: RaidNight(body); break;
        }
        if (_report is not null) Report(v);
        else if (guild.Dilemmas.Count > 0) Ask(v, guild.Dilemmas[0]);
        _toast.Left -= (float)GetProcessDeltaTime();
        if (_toast.Left > 0)
        {
            float w = P.Width(_toast.Text, 21) + 60;
            var r = new Rect2(v.X / 2 - w / 2, v.Y - 96, w, 52);
            P.Panel(r, Painter.Pale, 0.97f);
            P.Text(r.Position + new Vector2(0, 34), _toast.Text, 21, Colors.White, HorizontalAlignment.Center, w);
        }
        if (Saves.Problem is string p) P.Text(new Vector2(48, v.Y - 14), p, 16, Bad);
    }

    private static Color MoodColor(float m) => m > 0.6f ? Good : m > 0.35f ? new Color("#f0c65a") : Bad;
    private static string MoodWord(float m) => m > 0.8f ? "delighted" : m > 0.6f ? "content" : m > 0.45f ? "fine" : m > 0.3f ? "grumbling" : "fed up";
    private static Color QualityColor(Quality q) => q switch { Quality.Common => new Color("#c8c8c8"), Quality.Uncommon => new Color("#6fd86a"), Quality.Rare => new Color("#5aa0ff"), Quality.Epic => new Color("#c07aff"), _ => new Color("#ff9a3c") };
    private static int Score(Member m) => (int)MathF.Round(m.Power * 100);

    /// <summary>One raider in a list: class colour, name, what they do, power, mood and rest.</summary>
    private void Row(Rect2 r, Member m, bool on, Action act, string? note = null, Color? noteColor = null)
    {
        Color c = RaiderView.ColorOf(m.Def.Class);
        P.Panel(r, on ? Painter.Pale : r.HasPoint(Mouse) ? Painter.Gold : Painter.Gold.Darkened(0.62f));
        if (on) P.DrawRect(r, new Color(c, 0.14f));
        P.DrawRect(new Rect2(r.Position, new Vector2(6, r.Size.Y)), c);
        float mid = r.Position.Y + r.Size.Y / 2;
        bool tall = r.Size.Y > 40;
        P.Text(new Vector2(r.Position.X + 16, tall ? mid - 1 : mid + 6), m.Name, tall ? 19 : 16, c.Lightened(0.25f));
        if (tall) P.Text(new Vector2(r.Position.X + 16, mid + 18), $"{Classes.Get(m.Def.Class).Name}, {m.Role.ToString().ToLowerInvariant()}", 13, Soft);
        P.Text(new Vector2(r.Position.X, tall ? mid - 1 : mid + 6), note ?? Score(m).ToString(), tall ? 19 : 16, noteColor ?? Painter.Pale, HorizontalAlignment.Right, r.Size.X - 12);
        if (tall)
        {
            P.Bar(new Rect2(r.End.X - 92, mid + 8, 80, 5), m.Mood, MoodColor(m.Mood));
            P.Bar(new Rect2(r.End.X - 92, mid + 17, 80, 4), m.Rest, new Color("#5a9fd6"));
        }
        Hot(r, act, m.Name);
    }

    /// <summary>A grid of raiders that always fits its space.</summary>
    private void Grid(Rect2 a, IReadOnlyList<Member> who, Func<Member, bool> on, Action<Member> act, Func<Member, (string, Color)>? note = null)
    {
        int columns = who.Count > 33 ? 3 : who.Count > 13 ? 2 : 1, rows = Math.Max(1, (who.Count + columns - 1) / columns);
        float h = MathF.Min(60, a.Size.Y / rows), w = a.Size.X / columns;
        for (int i = 0; i < who.Count; i++)
        {
            Member m = who[i];
            (string, Color)? n = note?.Invoke(m);
            Row(new Rect2(a.Position.X + i / rows * w, a.Position.Y + i % rows * h, w - 9, h - 7), m, on(m), () => act(m), n?.Item1, n?.Item2);
        }
    }

    private IReadOnlyList<Member> Sorted(IEnumerable<Member> who) => who.OrderBy(m => m.Role).ThenByDescending(m => m.Power).ToList();

    // ---- raid night -----------------------------------------------------------------------------------

    private void RaidNight(Rect2 a)
    {
        const float left = 372, right = 470;
        // the twelve steps to the top
        float h = MathF.Min(68, a.Size.Y / Guild.Steps);
        for (int i = 0; i < Guild.Steps; i++)
        {
            EncounterDef b = Guild.StepAt(i);
            var r = new Rect2(a.Position.X, a.Position.Y + i * h, left, h - 8);
            bool open = guild.Unlocked(b), on = Guild.KeyOf(b) == Guild.KeyOf(_boss);
            float dim = open ? 1f : 0.35f;
            P.Panel(r, on ? Painter.Pale : open && r.HasPoint(Mouse) ? Painter.Gold : Painter.Gold.Darkened(open ? 0.55f : 0.78f));
            P.DrawRect(new Rect2(r.Position, new Vector2(6, r.Size.Y)), new Color(SpellFx.Tint(ArenaTheme.Of(b.ThemeId).Flame), dim));
            P.Text(r.Position + new Vector2(18, 26), b.Name, 19, new Color(1, 1, 1, dim));
            Color hard = b.Difficulty switch { Difficulty.Normal => Soft, Difficulty.Heroic => new Color("#c07aff"), _ => new Color("#ff9a3c") };
            P.Text(r.Position + new Vector2(18, 47), b.Difficulty.ToString(), 14, new Color(hard, hard.A * dim));
            string key = Guild.KeyOf(b), state = guild.ClearedThisWeek(b) ? "done this week" : guild.OnFarm(b) ? $"beaten {guild.Kills.GetValueOrDefault(key)}x" : guild.Best.TryGetValue(key, out float best) ? $"best {best * 100:0}%" : open ? "new" : "";
            P.Text(r.Position + new Vector2(0, 36), state, 15, guild.ClearedThisWeek(b) ? Good : Painter.Gold, HorizontalAlignment.Right, left - 14);
            if (open) Hot(r, () => _boss = b, key);
        }

        // who comes along
        float x = a.Position.X + left + 26, w = a.Size.X - left - right - 52;
        List<Member> raid = guild.Members.Where(m => _raid.Contains(m.Id)).ToList();
        int Count(Role role) => raid.Count(m => m.Role == role);
        P.Text(new Vector2(x, a.Position.Y + 22), $"{raid.Count} raiders: {Count(Role.Tank)} tanks, {Count(Role.Healer)} healers, {Count(Role.Melee)} melee, {Count(Role.Ranged)} ranged", 19, Painter.Pale);
        int k = 0;
        foreach (int size in new[] { 5, 10, 20, 40 })
        {
            Button(new Rect2(x + k * 98, a.Position.Y + 36, 90, 40), $"Best {size}", raid.Count == size, () => Pick(size), 16, guild.Members.Count >= size);
            k++;
        }
        P.Text(new Vector2(x + k * 98 + 8, a.Position.Y + 62), "or click raiders in and out", 15, Soft);
        Grid(new Rect2(x, a.Position.Y + 90, w, a.Size.Y - 90), Sorted(guild.Members), m => _raid.Contains(m.Id), m => { if (!_raid.Remove(m.Id)) _raid.Add(m.Id); });

        // the boss, and the button
        var info = new Rect2(a.End.X - right, a.Position.Y, right, a.Size.Y - 100);
        P.Panel(info, Painter.Gold.Darkened(0.4f), 0.9f);
        P.Text(info.Position + new Vector2(22, 40), _boss.Name, 28, Painter.Pale);
        P.Text(info.Position + new Vector2(22, 66), _boss.Difficulty == Difficulty.Normal ? _boss.Title : $"{_boss.Difficulty}: {_boss.Title}", 17, Soft);
        float line = info.Position.Y + 100;
        float wanted = 100 * _boss.Hardness, have = raid.Count > 0 ? raid.Average(m => m.Power) * 100 : 0;
        P.Text(new Vector2(info.Position.X + 22, line), $"Their power {have:0}", 18, have >= wanted * 0.92f ? Good : have >= wanted * 0.84f ? new Color("#f0c65a") : Bad);
        P.Text(new Vector2(info.Position.X, line), $"about {wanted * 0.92f:0} recommended", 16, Soft, HorizontalAlignment.Right, right - 22);
        line += 38;
        foreach (string s in _boss.Briefing.Prepend(_boss.Intro).Where(s => s != ""))
        {
            line += P.Paragraph(new Vector2(info.Position.X + 22, line), s, 17, new Color(1, 1, 1, 0.8f), right - 44) + 11;
            if (line > info.End.Y - 90) break;
        }
        string? problem = guild.Problem(_boss, raid);
        string? warning = raid.All(m => m.Role != Role.Tank) ? "Nobody here can hold the boss." : raid.All(m => m.Role != Role.Healer) ? "Nobody here can heal." : null;
        if ((problem ?? warning) is string note) P.Text(new Vector2(info.Position.X + 22, info.End.Y - 18), note, 17, Bad);
        Button(new Rect2(info.Position.X, a.End.Y - 84, right, 84), "Pull!", true, () => { guild.LastRaid = raid.Select(m => m.Id).ToList(); main.Pull(guild, _boss, raid); }, 34, problem is null);
    }

    // ---- people -----------------------------------------------------------------------------------------

    private void Roster(Rect2 a)
    {
        const float right = 1010;
        Grid(new Rect2(a.Position.X, a.Position.Y, a.Size.X - right - 14, a.Size.Y), Sorted(guild.Members), m => m == _who, Look);
        if (_who is not Member who) return;
        var r = new Rect2(a.End.X - right, a.Position.Y, 636, a.Size.Y);
        Inspect(r, who.Def, Everybody, (row, id) => Act(() => guild.Learn(who, row, id)));
        Wardrobe(new Rect2(r.End.X + 14, a.Position.Y, right - 650, a.Size.Y), who);
    }

    private Dictionary<string, string> Everybody => guild.Members.ToDictionary(m => m.Id, m => m.Name);

    private void Wardrobe(Rect2 r, Member m)
    {
        P.Panel(r, Painter.Gold.Darkened(0.35f), 0.9f);
        float x = r.Position.X + 18, w = r.Size.X - 36, y = r.Position.Y + 34;
        P.Text(new Vector2(x, y), "Gear", 21, Painter.Pale);
        P.Text(new Vector2(x, y), $"power {Score(m)}", 18, Colors.White, HorizontalAlignment.Right, w);
        y += 14;
        foreach (Slot slot in Enum.GetValues<Slot>())
        {
            Item? i = m.Worn(slot);
            var box = new Rect2(x, y, w, 52);
            P.Panel(box, i is null ? Painter.Gold.Darkened(0.75f) : QualityColor(i.Quality).Darkened(0.3f), 0.7f);
            P.Text(new Vector2(x + 10, y + 21), i?.Name ?? SlotNames[(int)slot], 16, i is null ? new Color(1, 1, 1, 0.3f) : QualityColor(i.Quality));
            P.Text(new Vector2(x + 10, y + 42), i is null ? "nothing yet" : i.Boon != Quirk.None ? Loot.Describe(i.Boon) : $"level {i.Level}, {i.From}", 12, Soft);
            y += 62;
        }
        y += 26;
        void Line(string label, string value, Color c) { P.Text(new Vector2(x, y), label, 16, Soft); P.Text(new Vector2(x, y), value, 16, c, HorizontalAlignment.Right, w); y += 27; }
        Line("Mood", MoodWord(m.Mood), MoodColor(m.Mood));
        Line("Rest", m.Rest > 0.8f ? "fresh" : m.Rest > 0.5f ? "a little tired" : "worn out", m.Rest > 0.5f ? Colors.White : Bad);
        Line("Wage", $"{m.Wage} gold a week", Colors.White);
        Line("With you", m.WeeksHere == 0 ? "since this week" : m.WeeksHere == 1 ? "1 week" : $"{m.WeeksHere} weeks", Colors.White);
        Line("Kills and deaths", $"{m.Kills} and {m.Deaths}", Colors.White);
        if (m.Leaving) P.Text(new Vector2(x, y), "Is packing their things.", 16, Bad);
        if (guild.Members.Contains(m))
            Button(new Rect2(x, r.End.Y - 58, w, 42), _firing ? "Really let them go?" : "Let go", _firing, () =>
            {
                if (!_firing) { _firing = true; return; }
                Act(() => guild.Dismiss(m));
                _raid.Remove(m.Id);
                Look(guild.Members.FirstOrDefault());
            }, 17, guild.Members.Count > 5);
        else Button(new Rect2(x, r.End.Y - 72, w, 56), $"Sign for {guild.FeeFor(m)} gold", true, () => { Act(() => guild.Sign(m)); Toast($"{m.Name} is one of you now."); Look(guild.Applicants.FirstOrDefault()); }, 19, guild.CanSign(m));
    }

    private void Recruits(Rect2 a)
    {
        const float right = 1010;
        var list = new Rect2(a.Position.X, a.Position.Y + 34, a.Size.X - right - 14, a.Size.Y - 34);
        P.Text(a.Position + new Vector2(0, 18), "Looking for a guild. New faces every week.", 17, Soft);
        Grid(list, Sorted(guild.Applicants), m => m == _who, Look, m => ($"{guild.FeeFor(m)} g", guild.CanSign(m) ? Painter.Pale : Bad));
        if (_who is not Member who || !guild.Applicants.Contains(who)) { P.Text(new Vector2(a.End.X - right, a.Position.Y + 60), "Nobody else is at the door.", 22, Soft); return; }
        var r = new Rect2(a.End.X - right, a.Position.Y, 636, a.Size.Y);
        Inspect(r, who.Def, Everybody, null);
        Wardrobe(new Rect2(r.End.X + 14, a.Position.Y, right - 650, a.Size.Y), who);
    }

    // ---- loot ----------------------------------------------------------------------------------------------

    private void LootCouncil(Rect2 a)
    {
        if (guild.Unclaimed.Count == 0) { P.Text(a.Position + new Vector2(0, 60), "Nothing to hand out. Bosses carry the good things.", 26, Soft); return; }
        if (_item is null || !guild.Unclaimed.Contains(_item)) _item = guild.Unclaimed[0];
        const float left = 520;
        float h = MathF.Min(74, (a.Size.Y - 70) / guild.Unclaimed.Count);
        for (int i = 0; i < guild.Unclaimed.Count; i++)
        {
            Item it = guild.Unclaimed[i];
            var r = new Rect2(a.Position.X, a.Position.Y + i * h, left, h - 8);
            P.Panel(r, it == _item ? Painter.Pale : r.HasPoint(Mouse) ? Painter.Gold : QualityColor(it.Quality).Darkened(0.5f));
            P.DrawRect(new Rect2(r.Position, new Vector2(6, r.Size.Y)), QualityColor(it.Quality));
            bool tall = h > 52;
            P.Text(r.Position + new Vector2(18, tall ? 28 : r.Size.Y / 2 + 6), it.Name, tall ? 20 : 16, QualityColor(it.Quality));
            if (tall) P.Text(r.Position + new Vector2(18, 51), $"{SlotNames[(int)it.Slot]}, from {it.From}", 14, Soft);
            P.Text(r.Position + new Vector2(0, tall ? 28 : r.Size.Y / 2 + 6), $"level {it.Level}", 16, Colors.White, HorizontalAlignment.Right, left - 14);
            Hot(r, () => _item = it, it.Name);
        }
        Button(new Rect2(a.Position.X, a.End.Y - 50, left, 50), "Hand everything out fairly", false, () => { Act(guild.ShareOut); Toast("Everything went to whoever needed it most."); });

        float x = a.Position.X + left + 30, w = a.End.X - x;
        List<Member> wanting = guild.Wanting(_item);
        P.Text(new Vector2(x, a.Position.Y + 24), $"Who gets {_item.Name}?", 26, QualityColor(_item.Quality));
        P.Text(new Vector2(x, a.Position.Y + 52), _item.Boon != Quirk.None ? Loot.Describe(_item.Boon) : wanting.Count == 0 ? "Nobody has any use for it." : "Whoever needs it more than the one you choose will take it to heart. Greedy ones most of all.", 17, Soft);
        float y = a.Position.Y + 74, row = MathF.Min(64, (a.Size.Y - 150) / Math.Max(1, wanting.Count));
        foreach (Member m in wanting)
        {
            var r = new Rect2(x, y, w - 190, row - 7);
            Row(r, m, false, () => { }, $"+{m.Gain(_item)}", Good);
            Item? now = m.Worn(_item.Slot);
            P.Text(new Vector2(x + w * 0.24f, y + r.Size.Y / 2 + 6), now is null ? "wears nothing there" : $"wears {now.Name}, level {now.Level}", 15, now is null ? Painter.Gold : Soft);
            Personality p = m.Def.Personality;
            P.Text(new Vector2(x + w * 0.55f, y + r.Size.Y / 2 + 6), p.Greed > 0.68f ? "wants it badly" : m.Mood < 0.4f ? "could use some good news" : "", 15, new Color("#d9702e"));
            Item it = _item;
            Button(new Rect2(x + w - 176, y, 176, row - 7), "Give", false, () => { Act(() => guild.Award(it, m)); Toast($"{m.Name} takes {it.Name}."); });
            y += row;
        }
        Item melt = _item;
        Button(new Rect2(x, a.End.Y - 50, 300, 50), "Melt it down for gold", false, () => { int worth = 0; Act(() => worth = guild.Salvage(melt)); Toast($"Worth {worth} gold as scrap."); });
    }

    // ---- the race ---------------------------------------------------------------------------------------------

    private void World(Rect2 a)
    {
        float w = a.Size.X * 0.52f, y = a.Position.Y;
        var ladder = guild.Rivals.Select(r => (r.Name, r.Motto, r.Progress, Us: false)).Append((guild.Name, "That is you", guild.Progress, true)).OrderByDescending(r => r.Item3).ThenByDescending(r => r.Item4).ToList();
        for (int i = 0; i < ladder.Count; i++)
        {
            var (name, motto, progress, us) = ladder[i];
            var r = new Rect2(a.Position.X, y, w, 78);
            P.Panel(r, us ? Painter.Pale : Painter.Gold.Darkened(0.6f));
            if (us) P.DrawRect(r, new Color(1f, 0.8f, 0.4f, 0.1f));
            P.Text(r.Position + new Vector2(18, 48), $"{i + 1}", 30, i == 0 ? Painter.Pale : Painter.Gold);
            P.Text(r.Position + new Vector2(66, 34), name, 22, us ? Painter.Pale : Colors.White);
            P.Text(r.Position + new Vector2(66, 60), motto, 15, Soft);
            P.Text(r.Position + new Vector2(0, 32), progress == 0 ? "nothing beaten" : Guild.Label(Guild.StepAt(progress - 1)), 16, Colors.White, HorizontalAlignment.Right, w - 18);
            for (int s = 0; s < Guild.Steps; s++) P.DrawRect(new Rect2(r.End.X - 18 - (Guild.Steps - s) * 22, r.Position.Y + 48, 18, 10), s >= progress ? new Color(1, 1, 1, 0.1f) : s < 4 ? Good : s < 8 ? new Color("#c07aff") : new Color("#ff9a3c"));
            y += 90;
        }
        float x = a.Position.X + w + 34, nw = a.End.X - x;
        P.Panel(new Rect2(x, a.Position.Y, nw, a.Size.Y), Painter.Gold.Darkened(0.4f), 0.9f);
        P.Text(new Vector2(x + 20, a.Position.Y + 36), "News", 24, Painter.Pale);
        y = a.Position.Y + 72;
        foreach (News n in guild.Log)
        {
            Color c = n.Kind switch { NewsKind.Good => Good, NewsKind.Bad => Bad, NewsKind.Loot => new Color("#5aa0ff"), NewsKind.Race => new Color("#ff9a3c"), _ => new Color(1, 1, 1, 0.8f) };
            P.Text(new Vector2(x + 20, y), $"Week {n.Week}", 15, Soft);
            y += P.Paragraph(new Vector2(x + 100, y), n.Text, 16, c, nw - 120) + 8;
            if (y > a.End.Y - 34) break;
        }
    }

    // ---- dialogs ------------------------------------------------------------------------------------------------

    private Rect2 Dialog(Vector2 v, float w, float h, Color edge)
    {
        Shield();
        P.DrawRect(new Rect2(Vector2.Zero, v), new Color(0, 0, 0, 0.55f));
        var r = new Rect2(v.X / 2 - w / 2, v.Y / 2 - h / 2, w, h);
        P.Panel(r, edge, 0.98f);
        return r;
    }

    private void Ask(Vector2 v, Dilemma d)
    {
        Rect2 r = Dialog(v, 860, 420, Painter.Gold);
        if (guild.Find(d.WhoId) is Member m)
        {
            if (_who != m) Look(m);
            PlaceModel(new Rect2(r.Position + new Vector2(16, 30), new Vector2(250, 360)));
            P.Text(r.Position + new Vector2(290, 56), m.Name, 30, RaiderView.ColorOf(m.Def.Class).Lightened(0.25f));
            P.Text(r.Position + new Vector2(0, 54), MoodWord(m.Mood), 18, MoodColor(m.Mood), HorizontalAlignment.Right, r.Size.X - 26);
        }
        P.Paragraph(r.Position + new Vector2(290, 104), d.Text, 21, Colors.White, r.Size.X - 320);
        for (int i = 0; i < d.Answers.Length; i++)
        {
            int choice = i;
            bool can = !(d.Kind == "quit" && i == 0 && guild.Find(d.WhoId) is Member q && guild.Gold < guild.RaiseFor(q)) && !(d.Kind == "feast" && i == 0 && guild.Gold < guild.FeastCost);
            Button(new Rect2(r.Position.X + 290, r.End.Y - 26 - (d.Answers.Length - i) * 62, r.Size.X - 320, 52), d.Answers[i], false, () => { Act(() => Toast(guild.Answer(d, choice))); Go(_tab); }, 20, can);
        }
    }

    private void Report(Vector2 v)
    {
        PullReport p = _report!;
        Rect2 r = Dialog(v, 760, p.Won ? 250 + 44 * p.Drops.Count : 300, p.Won ? Painter.Pale : Bad);
        string time = $"{(int)p.Seconds / 60}:{(int)p.Seconds % 60:00}";
        P.Text(r.Position + new Vector2(0, 62), p.Won ? p.FirstKill ? "First kill!" : "Victory" : "Wipe", 48, p.Won ? new Color("#ffd870") : new Color("#ff6a50"), HorizontalAlignment.Center, r.Size.X);
        P.Text(r.Position + new Vector2(0, 104), p.Won ? $"{Guild.Label(p.Boss)} fell after {time}. {p.Gold} gold." : $"{Guild.Label(p.Boss)} had {p.BossHealthLeft * 100:0}% left after {time}.", 21, Colors.White, HorizontalAlignment.Center, r.Size.X);
        float y = r.Position.Y + 150;
        foreach (Item i in p.Drops)
        {
            P.Text(new Vector2(r.Position.X + 120, y), i.Name, 21, QualityColor(i.Quality));
            P.Text(new Vector2(r.Position.X, y), $"{SlotNames[(int)i.Slot]}, level {i.Level}", 16, Soft, HorizontalAlignment.Right, r.Size.X - 120);
            y += 44;
        }
        if (!p.Won) P.Text(r.Position + new Vector2(0, 160), guild.PullsLeft > 0 ? $"{guild.PullsLeft} pulls left this week." : "That was the last pull of the week.", 19, Soft, HorizontalAlignment.Center, r.Size.X);
        float by = r.End.Y - 78, bw = (r.Size.X - 72) / 2;
        List<Member> raid = guild.Members.Where(m => _raid.Contains(m.Id)).ToList();
        bool again = !p.Won && guild.Problem(p.Boss, raid) is null;
        Button(new Rect2(r.Position.X + 24, by, bw, 54), "To the hall", !p.Won && !again, () => _report = null, 21);
        Button(new Rect2(r.Position.X + 48 + bw, by, bw, 54), p.Won ? "Hand out the loot" : "Pull again", true, () => { _report = null; if (p.Won) Go("loot"); else main.Pull(guild, p.Boss, raid); }, 21, p.Won || again);
    }
}
