using System;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>The first thing you see: go on with your guild, found a new one, or just fight.</summary>
public partial class Title(Main main) : Screen
{
    private static readonly string[] Names = ["Ashen Oath", "Last Pull", "Knights of the Wipe", "Emberwatch", "The Long Night", "Ninth Attempt", "Iron Lanterns", "Standing in Fire"];
    private Guild? _saved;
    private LineEdit? _name;

    protected override void Open()
    {
        _saved = Saves.Read();
        string[] stars = ["lightbringer", "reaver", "frostweaver", "warden", "stormcaller"];
        Stand(new RaiderDef("t", "Aldric" + GD.Randi() % 9, stars[GD.Randi() % stars.Length], Role.Tank, 100, new Personality(1, 0, 1, 1)) { Power = 1.7f });
    }

    protected override void Back() { if (_name is not null) Ask(false); }

    private void Ask(bool on)
    {
        _name?.QueueFree();
        _name = null;
        if (!on) return;
        _name = new LineEdit { Text = Names[GD.Randi() % Names.Length], MaxLength = 28, Alignment = HorizontalAlignment.Center };
        _name.AddThemeFontSizeOverride("font_size", 26);
        P.AddChild(_name);
        _name.GrabFocus();
        _name.SelectAll();
        _name.TextSubmitted += _ => Found();
    }

    private void Found()
    {
        string name = _name!.Text.Trim();
        if (name == "") return;
        Saves.SetAside();
        main.OpenHall(Guild.Found(name, (int)(GD.Randi() % int.MaxValue)));
    }

    protected override void Draw(Vector2 v)
    {
        PlaceModel(new Rect2(v.X * 0.5f, 60, v.X * 0.46f, v.Y - 90));
        float x = v.X * 0.1f, y = v.Y * 0.27f;
        P.Text(new Vector2(x, y), "Raid Fight", 92, Painter.Pale);
        P.Text(new Vector2(x + 4, y + 46), "Lead the guild. Call the fight. Blame the healers.", 24, Soft);
        y += 110;
        const float w = 460, h = 64;
        if (_name is not null)
        {
            P.Text(new Vector2(x, y + 20), "What shall they call you?", 24, Painter.Pale);
            (_name.Position, _name.Size) = (new Vector2(x, y + 42), new Vector2(w, 58));
            Button(new Rect2(x, y + 118, w, h), "Found the guild", true, Found, 24);
            Button(new Rect2(x, y + 194, w, 46), "Back", false, () => Ask(false));
            if (_saved is not null) P.Paragraph(new Vector2(x, y + 272), $"This replaces {_saved.Name}, week {_saved.Week}. The old save is kept as a file next to the new one.", 16, Soft, w);
            return;
        }
        if (_saved is not null)
        {
            Button(new Rect2(x, y, w, h + 16), $"Continue with {_saved.Name}", true, () => main.OpenHall(_saved), 24);
            P.Text(new Vector2(x, y + h + 46), $"Week {_saved.Week}, {_saved.Progress} of {Guild.Steps} bosses, {_saved.Members.Count} raiders", 17, Soft);
            y += h + 72;
        }
        Button(new Rect2(x, y, w, h), "Found a new guild", _saved is null, () => Ask(true), 24);
        Button(new Rect2(x, y + 80, w, h), "Single fight", false, main.OpenSetup, 24);
        Button(new Rect2(x, y + 160, w, h), "Quit", false, () => GetTree().Quit(), 24);
        if (Saves.Problem is string p) P.Paragraph(new Vector2(x, y + 256), p, 17, Bad, w);
    }
}
