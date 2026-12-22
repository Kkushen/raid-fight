using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>
/// Entry point. Opens the raid setup, or jumps straight into a fight or a posed picture from the command line (after --):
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
        else OpenSetup();
    }

    public static IReadOnlyList<RaiderDef> RaidOf(int size, int seed) => size == 5 ? Roster.Starting : Roster.Generate(seed, size);

    public void OpenSetup() => Show(new Setup(this));

    public void StartFight(EncounterDef boss, IReadOnlyList<RaiderDef> raid, int seed) => Show(new FightScene(this, boss, raid, seed));

    private void Show(Node next)
    {
        _screen?.QueueFree();
        SpellFx.Reset();
        _screen = next;
        AddChild(next);
    }
}
