using System;
using System.Collections.Generic;
using System.IO;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>One guild, saved as a file in the user's game folder. "save=name" on the command line uses another file.</summary>
public static class Saves
{
    private static string Path => ProjectSettings.GlobalizePath($"user://{Main.Args.GetValueOrDefault("save", "guild")}.json");
    public static string? Problem { get; private set; }

    public static bool Exists => File.Exists(Path);

    /// <summary>Written next to the old file first, so a crash halfway never costs a guild.</summary>
    public static void Write(Guild g)
    {
        if (Main.Args.ContainsKey("hall")) return; // example guilds are not saved
        try
        {
            File.WriteAllText(Path + ".new", g.Save());
            File.Move(Path + ".new", Path, overwrite: true);
            Problem = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Problem = $"The guild could not be saved: {e.Message}"; }
    }

    public static Guild? Read()
    {
        try { return Exists ? Guild.Load(File.ReadAllText(Path)) : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or InvalidDataException) { Problem = "The saved guild could not be read."; return null; }
    }

    /// <summary>Keeps the guild that is about to be replaced, in case it is missed.</summary>
    public static void SetAside()
    {
        if (Exists) File.Move(Path, $"{Path}.{DateTime.Now:yyyyMMdd-HHmmss}.old", overwrite: true);
    }
}
