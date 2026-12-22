using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using RaidFight.Sim;

namespace RaidFight;

/// <summary>Raid setup: pick a boss and a raid size, look at who is coming, and change their talents.</summary>
public partial class Setup(Main main) : Screen
{
    private EncounterDef _boss = Encounters.All[0];
    private RaiderDef[] _raid = [];
    private int _size = 5, _seed = 1, _who;

    protected override void Open()
    {
        _raid = Main.RaidOf(_size, _seed).ToArray();
        Stand(_raid[_who]);
    }

    protected override void Back() => main.OpenTitle();

    private void Resize(int size) { (_size, _who) = (size, 0); _raid = Main.RaidOf(size, _seed).ToArray(); Stand(_raid[_who]); }
    private void Reroll() { _seed++; _who = 0; _raid = Roster.Generate(_seed, _size).ToArray(); Stand(_raid[_who]); }

    private void Learn(int row, string id)
    {
        RaiderDef r = _raid[_who];
        TalentDef[] options = Classes.Get(r.Class).Tree[row];
        List<string> kept = r.Talents.Where(t => options.All(o => o.Id != t)).ToList();
        if (!r.Talents.Contains(id)) kept.Add(id);
        _raid[_who] = r with { Talents = kept };
    }

    protected override void Draw(Vector2 v)
    {
        P.Text(new Vector2(48, 66), "Assemble the raid", 44, Painter.Pale);

        // bosses
        float x = 48, w = 330;
        for (int i = 0; i < Encounters.All.Length; i++)
        {
            EncounterDef b = Encounters.All[i];
            var r = new Rect2(x, 104 + i * 92, w, 80);
            bool on = b == _boss, over = r.HasPoint(P.GetLocalMousePosition());
            P.Panel(r, on ? Painter.Pale : over ? Painter.Gold : Painter.Gold.Darkened(0.55f));
            P.DrawRect(new Rect2(r.Position, new Vector2(7, r.Size.Y)), SpellFx.Tint(ArenaTheme.Of(b.ThemeId).Flame));
            P.Text(r.Position + new Vector2(22, 32), b.Name, 21, Colors.White);
            P.Text(r.Position + new Vector2(22, 58), b.Title, 16, new Color(1, 1, 1, 0.65f));
            Hot(r, () => _boss = b);
        }
        float y = 104 + Encounters.All.Length * 92 + 26;
        P.Text(new Vector2(x, y), "Raid size", 19, Painter.Pale);
        int k = 0;
        foreach (int size in new[] { 5, 10, 20, 40 }) { Button(new Rect2(x + k * 84, y + 14, 76, 46), size.ToString(), _size == size, () => Resize(size), 21); k++; }
        Button(new Rect2(x, y + 76, w, 44), "Call other raiders", false, Reroll);
        Button(new Rect2(x, v.Y - 112, w, 70), "Pull!", true, () => main.StartFight(_boss, _raid, _seed), 30);

        // what to know before pulling, in the space under the shorter raid lists
        if (_raid.Length <= 10)
        {
            float top = 104 + _raid.Length * MathF.Min(66, (v.Y - 160) / _raid.Length) + 14;
            var note = new Rect2(418, top, v.X - 418 - 700 - 10, v.Y - top - 42);
            if (note.Size.Y > 150)
            {
                P.Panel(note, Painter.Gold.Darkened(0.55f), 0.8f);
                P.Text(note.Position + new Vector2(20, 34), "What to know", 21, Painter.Pale);
                float line = note.Position.Y + 66;
                foreach (string s in _boss.Briefing.Prepend(_boss.Intro).Where(s => s != ""))
                {
                    float used = P.Paragraph(new Vector2(note.Position.X + 20, line), s, 17, new Color(1, 1, 1, line < note.Position.Y + 67 ? 0.9f : 0.7f), note.Size.X - 40);
                    line += used + 10;
                    if (line > note.End.Y - 26) break;
                }
            }
        }

        // the raid
        float rx = 418, rw = v.X - rx - 700;
        int columns = _raid.Length > 20 ? 2 : 1, perColumn = (_raid.Length + columns - 1) / columns;
        float rowH = MathF.Min(66, (v.Y - 160) / perColumn), colW = rw / columns;
        for (int i = 0; i < _raid.Length; i++)
        {
            RaiderDef d = _raid[i];
            int index = i;
            var r = new Rect2(rx + i / perColumn * colW, 104 + i % perColumn * rowH, colW - 10, rowH - 7);
            Color c = RaiderView.ColorOf(d.Class);
            P.Panel(r, _who == i ? Painter.Pale : r.HasPoint(P.GetLocalMousePosition()) ? Painter.Gold : Painter.Gold.Darkened(0.6f));
            P.DrawRect(new Rect2(r.Position, new Vector2(6, r.Size.Y)), c);
            bool tall = rowH > 50;
            P.Text(r.Position + new Vector2(16, tall ? 25 : r.Size.Y * 0.5f + 6), d.Name, tall ? 20 : 16, c.Lightened(0.25f));
            string what = $"{Classes.Get(d.Class).Name}, {d.Role.ToString().ToLowerInvariant()}";
            if (tall) P.Text(r.Position + new Vector2(16, 47), what, 14, new Color(1, 1, 1, 0.65f));
            else if (colW > 250) P.Text(r.Position + new Vector2(0, r.Size.Y * 0.5f + 5), what, 12, new Color(1, 1, 1, 0.6f), HorizontalAlignment.Right, r.Size.X - 8);
            if (tall && d.Temper != "") P.Text(r.Position + new Vector2(0, 27), d.Temper, 15, Painter.Gold, HorizontalAlignment.Right, r.Size.X - 12);
            Hot(r, () => { _who = index; Stand(_raid[_who]); });
        }

        Inspect(new Rect2(v.X - 684, 104, 636, v.Y - 146), _raid[_who], _raid.ToDictionary(r => r.Id, r => r.Name), Learn);
        Button(new Rect2(v.X - 208, 34, 160, 44), "Back", false, main.OpenTitle);
    }
}
