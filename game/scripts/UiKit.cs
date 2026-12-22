using System;
using Godot;

namespace RaidFight;

/// <summary>One full-area control that is painted by code. Shared drawing helpers keep every screen in the same style.</summary>
public sealed partial class Painter : Control
{
    public Action? Paint;
    public static readonly Color Gold = new("#c9a05a"), Pale = new("#ffe9b8"), Ink = new(0.03f, 0.02f, 0.04f);
    private static readonly Font Serif = new SystemFont { FontNames = ["Palatino Linotype", "Georgia", "DejaVu Serif"], FontWeight = 700 };

    public override void _Draw() => Paint?.Invoke();

    public float Width(string text, int size) => Serif.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;

    public void Text(Vector2 at, string text, int size, Color c, HorizontalAlignment align = HorizontalAlignment.Left, float width = -1)
    {
        DrawStringOutline(Serif, at, text, align, width, size, size > 26 ? 8 : 5, new Color(Ink, c.A * 0.9f));
        DrawString(Serif, at, text, align, width, size, c);
    }

    /// <summary>Wrapped body text. Returns the height it used.</summary>
    public float Paragraph(Vector2 at, string text, int size, Color c, float width)
    {
        DrawMultilineString(Serif, at, text, HorizontalAlignment.Left, width, size, -1, c);
        return Serif.GetMultilineStringSize(text, HorizontalAlignment.Left, width, size).Y;
    }

    public void Panel(Rect2 r, Color edge, float alpha = 0.85f)
    {
        DrawRect(r.Grow(3), new Color(0.02f, 0.015f, 0.03f, alpha));
        DrawRect(r, new Color(0.10f, 0.085f, 0.125f, alpha));
        DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, MathF.Min(40, r.Size.Y * 0.45f))), new Color(1, 1, 1, 0.03f));
        DrawRect(r.Grow(1), edge, false, 2f);
    }

    public void Bar(Rect2 r, float f, Color c)
    {
        f = Mathf.Clamp(f, 0, 1);
        DrawRect(r.Grow(1.5f), new Color(0.02f, 0.015f, 0.03f, 0.95f));
        DrawRect(r, c.Darkened(0.78f));
        var fill = new Rect2(r.Position, new Vector2(r.Size.X * f, r.Size.Y));
        DrawRect(fill, c.Darkened(0.18f));
        DrawRect(new Rect2(fill.Position, new Vector2(fill.Size.X, fill.Size.Y * 0.45f)), c.Lightened(0.14f));
    }
}
