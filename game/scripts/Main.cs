using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Entry point. Opens the title screen, or jumps straight into a fight or a posed picture from the command line (after --):
/// hall=raid|roster|recruits|loot|world weeks=n | single |
/// boss=id size=5|10|20|40 seed=n auto at=seconds | shot=raid|boss|portrait class=id | out=file.png wait=seconds | bench
/// </summary>
public partial class Main : Node
{
    public static Dictionary<string, string> Args { get; } = new();

    public static float Number(string key, float fallback) =>
        Args.TryGetValue(key, out string? v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : fallback;

    private Node? _screen;

    public override void _Ready()
    {
        foreach (string a in OS.GetCmdlineUserArgs())
        {
            string[] kv = a.Split('=', 2);
            Args[kv[0]] = kv.Length > 1 ? kv[1] : "";
        }
        if (Args.TryGetValue("sounds", out string? folder)) { Audio.Export(folder); GetTree().Quit(); return; }
        Audio.Prepare();
        EncounterDef boss = Encounters.Get(Args.GetValueOrDefault("boss", Encounters.All[0].Id));
        int size = (int)Number("size", 5), seed = (int)Number("seed", GD.Randi() % 100000);
        if (Args.TryGetValue("shot", out string? shot) && shot != "fight") Show(new Gallery(boss, shot));
        else if (shot == "fight" || Args.ContainsKey("boss") || Args.ContainsKey("size")) StartFight(boss, RaidOf(size, seed), seed);
        else if (Args.TryGetValue("hall", out string? tab)) ShowExample(tab, seed);
        else if (Args.ContainsKey("single")) OpenSetup();
        else OpenTitle();
        if (Args.ContainsKey("halltest")) AddChild(new HallTest(this));
    }

    /// <summary>The guild being played, if any. Saved whenever something about it changes.</summary>
    public Guild? Guild { get; private set; }
    public Node? Current => _screen;

    public void OpenTitle() => Show(new Title(this));

    public void OpenHall(Guild guild, string tab = "raid", PullReport? report = null)
    {
        Guild = guild;
        Saves.Write(guild);
        Show(new GuildHall(this, guild, tab, report));
    }

    /// <summary>Takes a guild's raid into a fight. Walking out early counts as a wipe.</summary>
    public void Pull(Guild guild, EncounterDef boss, IReadOnlyList<Member> raid)
    {
        Fight fight = guild.StartPull(boss, raid);
        Saves.Write(guild);
        void Back() => OpenHall(guild, "raid", guild.Finish(fight));
        Show(new FightScene(fight, Back, Back, "Enter: back to the guild hall"));
    }

    /// <summary>A guild a few weeks in, for pictures: hall=tab weeks=n. Never touches the real save.</summary>
    private void ShowExample(string tab, int seed)
    {
        Guild g = Guild.Found("Ashen Oath", seed);
        int weeks = (int)Number("weeks", 4);
        for (int w = 0; w < weeks; w++) Manager.PlayWeek(g, seed, finishWeek: w < weeks - 1 || tab != "loot");
        if (tab == "loot") foreach (int step in new[] { 0, 1 }) g.Unclaimed.AddRange(Loot.Drop(Guild.StepAt(Math.Min(Guild.Steps - 1, g.Progress + step)), [.. g.Members.Select(m => m.Wears)], new Random(seed + step)));
        if (tab != "dilemma") while (g.Dilemmas.Count > 0) g.Answer(g.Dilemmas[0], 0);
        else if (g.Dilemmas.Count == 0) g.Dilemmas.Add(new Dilemma("feast", g.Members[0].Id, null, $"{g.Members[0].Name} suggests a feast to lift spirits. It would cost {g.FeastCost} gold.", ["Pour the ale", "Not this week"]));
        PullReport? report = tab != "report" ? null : new PullReport(Guild.StepAt(4), true, true, 0f, 187f, Loot.Drop(Guild.StepAt(4), [.. g.Members.Select(m => m.Wears)], new Random(seed)), 912);
        Show(new GuildHall(this, g, tab is "dilemma" or "report" ? "raid" : tab, report));
    }

    public static IReadOnlyList<RaiderDef> RaidOf(int size, int seed) => size == 5 ? Roster.Starting : Roster.Generate(seed, size);

    public void OpenSetup() => Show(new Setup(this));

    public void StartFight(EncounterDef boss, IReadOnlyList<RaiderDef> raid, int seed) =>
        Show(new FightScene(new Fight(seed, boss, raid), () => StartFight(boss, raid, seed + 1), OpenSetup, "Enter: pull again      Esc: back to raid setup"));

    private void Show(Node next)
    {
        _screen?.QueueFree();
        SpellFx.Reset();
        _screen = next;
        AddChild(next);
    }
}
