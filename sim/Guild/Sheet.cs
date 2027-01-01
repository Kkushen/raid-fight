using System.Globalization;

namespace RaidFight.Sim;

/// <summary>One line on a raider's sheet. Means says what the stat does, Now what it does for this raider at the moment, in real numbers.</summary>
public sealed record StatLine(string Id, string Name, string Value, string Means, string Now, bool Habit)
{
    public int DrillPrice { get; init; }          // 0: cannot be drilled
    public string AfterDrill { get; init; } = ""; // Now, one drill later
}

/// <summary>
/// Explains stats in the numbers of one raider. Seconds come from <see cref="Habits"/>. The other sentences follow the formulas in
/// the fight (WantsToFinishCast and Hurt), so whoever changes one of those changes it here too.
/// </summary>
public static class Sheet
{
    // Describe the tradeoff, without prescribing a winner for the next drop.
    public static string GearGuide(Member m) => m.Def.Class switch
    {
        "dawnguard" => "Stamina absorbs big hits. Sunstrike crits build Resolve for Shield of Dawn.",
        "warden" => "Stamina buys time under pressure. Direct crits return Rage for Counter Guard.",
        "painbearer" => "Stamina raises your health. Fist Blow crits build Burden for Shake Off.",
        "frostweaver" when m.Def.Talents.Contains("frostweaver_brisk") => "Brisk Cold needs four Frost. Frost Cut crits help reach Shatter sooner.",
        "frostweaver" => "Frost Cut crits build extra Frost for Shatter. Intellect strengthens every hit.",
        "pyromancer" => "Fireball crits build extra Embers for Pyroblast. Haste spends mana faster.",
        "sunwing" => "Bright Swing crits build extra Light for Dive. Strength boosts both hits.",
        "shadowblade" or "nightfang" => "Direct crits return Energy. Haste speeds up both attacks and Energy recovery.",
        "ranger" => "Direct crits return Focus. Haste fits more shots between movements.",
        "hexweaver" => "Haste speeds up curse ticks. Only direct crits return mana.",
        "tinker" => "Haste speeds up casts and damage over time. Crit adds burst damage.",
        "revenant" => "Haste shortens Gather Souls. Agility makes every soul hit harder.",
        "reaver" => "Frenzy already grants attack speed. Crit adds burst to those fast swings.",
        "lightbringer" => "Direct crits return mana. Spirit sustains long fights when Haste drains it.",
        "wildkeeper" => "Haste speeds up healing ticks. Spirit helps keep heals running on long pulls.",
        "tidecaller" => "Crit boosts Healing Wave. Add Spirit if faster casts drain your mana.",
        "stormkeeper" => "Intellect strengthens heals. Direct crits also restore mana.",
        _ => ""
    };

    private static string S(float seconds) => MathF.Max(0f, seconds).ToString("0.0", CultureInfo.InvariantCulture) + " s";

    /// <param name="guild">Where they are, or null: its manager's talents change health and what a drill costs.</param>
    public static List<StatLine> Of(Member m, Guild? guild = null)
    {
        float health = m.Def.MaxHp * (guild?.Backing.Health ?? 1f);
        ClassDef cls = Classes.Get(m.Def.Class);
        Stats s = m.AllStats;
        int main = (int)MathF.Round((m.Power - 1f) * 100f);
        SpellDef[] kit = Skills.Trained(Guild.Kit(m), m.Ranks);
        SpellDef usual = (m.Role == Role.Healer ? kit.Where(x => x.IsHeal).MaxBy(x => x.Amount) : kit.LastOrDefault(x => x.Amount > 0f && x.Use == Use.Always)) ?? kit[^1]; // what they press most
        float critDamage = Talents.Gains(cls, m.Def.Talents).CritDamage;
        string critical = critDamage == Skills.CritMultiplier ? "Critical hits and heals land for 180%." : "Critical hits deal 200% damage. Critical heals land for 180%.";
        string gives = cls.MostCharges > 0 ? cls.Kit.FirstOrDefault(x => x.Lights > 0 && x.Amount > 0f) is SpellDef builder ? $" A critical {builder.Name} also gives one more {Singular(cls.Charges)}." : ""
            : cls.Resource == Resource.None ? "" : $" A direct crit also gives back {Skills.Num(Skills.CritGives(cls))} {cls.Resource.ToString().ToLowerInvariant()}.";
        var lines = new List<StatLine>
        {
            new(m.Main.ToString().ToLowerInvariant(), m.Main.ToString(), $"+{main}", $"One point adds 1% base damage and healing. Every 5 XP adds one point and 1% base health up to level 10.",
                $"{usual.Name} {(usual.IsHeal ? "heals" : "hits")} for {Skills.Num(usual.Amount * m.Power)} instead of {Skills.Num(usual.Amount)}. Health comes from XP, armour and Stamina.", false),
            new("crit", "Crit", $"{s.Crit}%", $"{critical}{gives}",
                s.Crit == 0 ? "Nothing yet. Look for gear with crit." : $"About one in {MathF.Round(100f / s.Crit)} hits is critical.", false),
            new("haste", "Haste", $"{s.Haste}%", $"One point makes attacks, casts and everything over time 1% faster.{(cls.Resource == Resource.Mana ? " Mana can run out sooner. Spirit restores it." : "")}",
                s.Haste == 0 ? "Nothing yet. Look for gear with haste." : $"What took 10 seconds takes {S(10f / (1f + s.Haste / 100f))}.", false),
            new("stamina", "Stamina", $"+{s.Stamina}", "One point is 1.5% more health, on top of XP and armour.", $"Health is {Skills.Num(health * (m.Vitality + s.MoreHealth))} instead of {Skills.Num(health * m.Vitality)}.", false),
        };
        if (cls.Resource == Resource.Mana)
            lines.Add(new("spirit", "Spirit", s.Spirit.ToString(), "One point is one more mana a minute.", $"{Skills.Num((cls.ComesBack + s.ManaPerSecond) * 60f)} mana come back every minute, out of 100.", false));

        lines.Add(Habit(m, guild, "rotation", "Rotation", p => p.Rotation, "How well they play their class: the right spell, no gaps, and cooldowns used at once.",
            p => (Habits.WrongSpell(p) > 0.02f ? $"Presses the wrong spell {MathF.Round(100f * Habits.WrongSpell(p))}% of the time, leaves cooldowns lying {MathF.Round(100f * Habits.ForgetsCooldown(p))}% longer, and loses" : "Always picks the right spell, and loses")
                + $" about {S(MathF.Max(0f, Habits.Gap(p)))} between two spells." + (Habits.Overlaps(p) > 0.005f ? $" Has the next one ready {MathF.Round(100f * Habits.Overlaps(p))}% sooner." : "")));
        bool close = cls.UpClose || m.Role is Role.Tank or Role.Melee;
        lines.Add(Habit(m, guild, "footwork", "Footwork", p => p.Footwork, "How well they move. Bad feet mean more running, fewer spells, and more hits taken.",
            p => $"Runs at {MathF.Round(100f * Habits.Pace(p))}% speed{(!close ? $", and moves without need every {S(Habits.StandsStill(p))}" : p.Footwork < Personality.Usual ? $", and shuffles about without need every {S(Habits.ShufflesEvery(p))}" : "")}."
                + (Habits.RunsTooFar(p) > 0.2f ? $" Runs up to {Skills.Num(2f * Habits.RunsTooFar(p))} m too far, and needs {S(Habits.FindsFeet(p))} to get back to work." : "")));
        lines.Add(Habit(m, guild, "awareness", "Awareness", p => p.Awareness, "How soon they see danger, stray casts and adds, and how late a call still helps them.",
            p => $"Starts to run about {S(Habits.NoticesAfter(p))} after danger shows. Wants a call about {S(Habits.BestCall(p))} ahead, and {S(Habits.CallWindow(p).Latest)} is nearly too late."));
        lines.Add(Habit(m, guild, "discipline", "Discipline", p => p.Discipline, "How fast and exactly they do what you say, how long they remember it, and whether they soak for the others.",
            p => $"Follows an order after about {S(Habits.FollowsAfter(p))}. Has half forgotten a call after {S(Habits.CallWindow(p).Earliest)}."));
        lines.Add(Habit(m, guild, "composure", "Composure", p => p.Composure, "How calm pain leaves them. Stress slows them down and makes them run the wrong way.",
            p => $"Losing half their health adds {MathF.Round(50f * (1.2f - p.Composure))}% stress. Likes about {Skills.Num(Habits.KeepsAway(p))} m between themselves and the next raider."));
        lines.Add(Habit(m, guild, "greed", "Greed", p => p.Greed, "How much they risk to finish a cast. It cannot be drilled out of anybody.",
            p => Habits.CastGamble(p) > 0f ? $"May delay moving up to {S(Habits.CastGamble(p))} to finish casting. A Dodge warning helps." : $"Leaves danger with about {S(0.7f - p.Greed)} to spare."));
        lines.Add(new("mood", "Mood", $"{MathF.Round(m.Mood * 100f)}", "Wins, loot and ale lift it. Losing and seeing others get the loot lower it.",
            m.Mood < 0.5f ? $"Too low: reacts {S((0.5f - m.Mood) * 0.6f)} later and takes longer between casts." : "Good enough. Only below 50 does it slow them down.", true));
        return lines;
    }

    private static string Singular(string charges) => charges.EndsWith('s') && !charges.EndsWith("ss") ? charges[..^1].ToLowerInvariant() : charges.ToLowerInvariant();

    private static StatLine Habit(Member m, Guild? guild, string id, string name, Func<Personality, float> of, string means, Func<Personality, string> now)
    {
        Personality p = m.Def.Personality;
        var line = new StatLine(id, name, $"{MathF.Round(of(p) * 100f)}", means, now(p), true);
        if (!Guild.CanDrill(m, id)) return line;
        float up = MathF.Min(Prices.DrillsUpTo, of(p) + Prices.DrillGives);
        Personality after = id switch { "awareness" => p with { Awareness = up }, "composure" => p with { Composure = up }, "rotation" => p with { Rotation = up }, "footwork" => p with { Footwork = up }, _ => p with { Discipline = up } };
        return line with { DrillPrice = guild?.DrillPrice(m.Drills) ?? Prices.ForDrill(m.Drills), AfterDrill = $"Drill for +{MathF.Round((up - of(p)) * 100f)} points ({MathF.Round(of(p) * 100f)} to {MathF.Round(up * 100f)}). {now(after)}" };
    }
}
