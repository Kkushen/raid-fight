using System.Globalization;

namespace RaidFight.Sim;

/// <summary>
/// Trained spells. A rank makes a spell 3% stronger. The big ones, and those without any numbers, are ready 3% sooner instead.
/// Also says in words what a spell does for one raider, with their gear and training counted in.
/// </summary>
public static class Skills
{
    public const int MostRanks = 3;
    private const float PerRank = 0.03f, Big = 30f; // seconds of cooldown from which a spell counts as big

    public static readonly IReadOnlyDictionary<string, int> None = new Dictionary<string, int>();

    public const float CritMultiplier = 1.8f;

    /// <summary>What a critical hit gives back of mana, energy, focus or rage. Classes that count charges get one more of those instead, from the spells that build them.</summary>
    public static float CritGives(ClassDef cls) => cls.Resource switch { Resource.None => 0f, Resource.Mana => 1f, _ => 3f };

    private static bool HasNumbers(SpellDef s) => s.Amount > 0f || HasNumbers(s.Aura) || HasNumbers(s.CasterAura) || (s.Then is not null && HasNumbers(s.Then));
    private static bool HasNumbers(AuraDef? a) => a is not null && (a.TickAmount > 0f || a.Absorb > 0f || a.HitHeals > 0f || a.Block > 0f || a.Edge > 0f);

    public static bool ComesSooner(SpellDef s) => s.Cooldown >= Big || (s.Cooldown > 0f && !HasNumbers(s));
    public static bool CanTrain(SpellDef s) => ComesSooner(s) || HasNumbers(s);

    public static SpellDef Trained(SpellDef s, int rank)
    {
        if (rank <= 0 || !CanTrain(s)) return s;
        rank = Math.Min(rank, MostRanks);
        return ComesSooner(s) ? s with { Cooldown = s.Cooldown * (1f - PerRank * rank) } : Stronger(s, 1f + PerRank * rank);
    }

    public static SpellDef[] Trained(SpellDef[] kit, IReadOnlyDictionary<string, int> ranks) =>
        ranks.Count == 0 ? kit : [.. kit.Select(s => Trained(s, ranks.GetValueOrDefault(s.Id)))];

    private static SpellDef Stronger(SpellDef s, float by) => s with
    {
        Amount = s.Amount * by, PerStack = s.PerStack * by, Aura = Stronger(s.Aura, by), CasterAura = Stronger(s.CasterAura, by),
        Then = s.Then is null ? null : Stronger(s.Then, by),
    };

    private static AuraDef? Stronger(AuraDef? a, float by) => a is null ? null : a with
    {
        TickAmount = a.TickAmount * by, Absorb = a.Absorb * by, HitHeals = a.HitHeals * by, Block = a.Block * by, Thorns = a.Thorns * by, Edge = a.Edge * by,
        EndsWith = a.EndsWith is null ? null : Stronger(a.EndsWith, by),
    };

    // ---- in words -------------------------------------------------------------------------------------

    /// <summary>As many decimals as a small upgrade needs to show: two below 10, one below 100.</summary>
    internal static string Num(float n) => n.ToString(n >= 100f ? "0" : n >= 10f ? "0.#" : "0.##", CultureInfo.InvariantCulture);
    private static string Share(float f) => Num(MathF.Round(MathF.Abs(1f - f) * 100f)) + "%";

    /// <summary>What it does, with real numbers. Power is what the main stat makes of the caster, 1 without gear.</summary>
    public static string Describe(SpellDef s, ClassDef cls, float power)
    {
        var says = new List<string>();
        Effect(s, power, says);
        if (s.Leap != Leap.None) says.Add(s.Leap == Leap.Away ? "Jumps out of danger." : "Jumps to an enemy.");
        if (s.Hides) says.Add("Adds lose interest.");
        if (s.Leech > 0f) says.Add($"Heals the caster for {Num(s.Leech * 100f)}% of the damage.");
        if (s.Gift > 0f) says.Add($"Heals the most hurt ally for {Num(s.Gift * 100f)}% of the damage.");
        if (s.Finisher > 1f) says.Add($"Hits {Share(s.Finisher)} harder below 30% health.");
        if (s.Gives > 0f) says.Add($"Gives {Num(s.Gives)} {Fuel(cls)}.");
        if (s.Lights > 0 && cls.Charges != "") says.Add($"Adds {s.Lights} to {cls.Charges.ToLowerInvariant()}.");
        if (s.Spends > 0 && cls.Charges != "") says.Add($"Uses {s.Spends} {cls.Charges.ToLowerInvariant()}.");
        if (s.Cost > 0f) says.Add($"Costs {Num(s.Cost)} {Fuel(cls)}.");
        if (s.CastTime > 0f && !s.Channel) says.Add($"Takes {Num(s.CastTime)} s to cast.");
        if (s.Cooldown > 0f) says.Add($"Ready every {Num(s.Cooldown)} s.");
        return string.Join(' ', says);
    }

    private static string Fuel(ClassDef cls) => cls.Resource == Resource.None ? "" : cls.Resource.ToString().ToLowerInvariant();

    private static void Effect(SpellDef s, float power, List<string> says)
    {
        string whom = s.Aim switch
        {
            Aim.Blast => s.IsHeal ? "everybody close by" : "every enemy close by",
            Aim.Front => "every enemy in front",
            Aim.Chain => $"up to {s.Targets} {(s.IsHeal ? "allies" : "enemies")}",
            Aim.Group => s.Targets >= 40 ? "everybody near" : $"the {s.Targets} most hurt",
            Aim.Tank => "the tank",
            Aim.Self => "the caster",
            _ => "",
        };
        string how = s.Channel ? $" every {Num(s.TickEvery)} s for {Num(s.CastTime)} s" : "", first = s.Aim == Aim.Chain && s.Rest < 1f ? $", {Num(s.Amount * s.Rest * power)} after the first" : "";
        if (s.Amount > 0f) says.Add($"{(s.IsHeal || s.Aim == Aim.Self ? "Heals" : "Hits")}{(whom == "" ? "" : " " + whom)} for {Num(s.Amount * power)}{first}{how}.");
        if (s.PerStack > 0f) says.Add($"{Num(s.PerStack * power)} more for every stack it uses up.");
        if (s.Aura is not null) Aura(s.Aura, power, says);
        if (s.CasterAura is not null) Aura(s.CasterAura, power, says);
        if (s.Then is not null) Effect(s.Then, power, says);
    }

    private static void Aura(AuraDef a, float power, List<string> says)
    {
        string lasts = $" for {Num(a.Duration)} s", stacks = a.MaxStacks > 1 ? $", up to {a.MaxStacks} times" : "";
        if (a.TickAmount > 0f) says.Add($"{(a.Harmful || a.Field > 0f ? "Hurts" : "Heals")} for {Num(a.TickAmount * power)} every {(a.TickEvery == 1f ? "second" : Num(a.TickEvery) + " s")}{lasts}{stacks}.");
        if (a.Absorb > 0f) says.Add($"A shield takes {Num(a.Absorb * power)} damage{lasts}.");
        if (a.HitHeals > 0f) says.Add($"The next {a.MaxStacks} hits heal for {Num(a.HitHeals * power)}.");
        if (a.Block > 0f) says.Add($"Blocks {Num(a.Block)} of every hit{lasts}.");
        if (a.Thorns > 0f) says.Add($"Every blocked hit deals {Num(a.Thorns * power)} back.");
        if (a.Edge > 0f) says.Add($"The next strike hits for {Num(a.Edge * power)} more.");
        if (a.DamageDone != 1f) says.Add($"{Share(a.DamageDone)} {(a.DamageDone > 1f ? "more" : "less")} damage dealt{lasts}{stacks}.");
        if (a.DamageTaken != 1f) says.Add($"{Share(a.DamageTaken)} {(a.DamageTaken > 1f ? "more" : "less")} damage taken{lasts}{stacks}.");
        if (a.Haste != 1f) says.Add($"{Share(a.Haste)} faster{lasts}{stacks}.");
        if (a.Speed > 1f) says.Add($"Runs {Share(a.Speed)} faster{lasts}.");
        if (a.Growth > 1f) says.Add($"Heals over time work {Num(a.Growth)} times as fast{lasts}.");
        if (a.Fester > 1f) says.Add($"Damage over time works {Num(a.Fester)} times as fast{lasts}.");
        if (a.Refuel > 1f) says.Add($"Energy comes back {Num(a.Refuel)} times as fast{lasts}.");
        if (a.Price > 1f) says.Add($"Spells cost {Num(a.Price)} times as much{lasts}.");
        if (a.Grudge > 1f) says.Add($"The caster hurts the target {Share(a.Grudge)} more{lasts}.");
        if (a.Stuns) says.Add($"{(a.AddsOnly ? "Adds" : "They")} cannot move or swing{lasts}.");
    }
}
