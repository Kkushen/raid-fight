namespace RaidFight.Sim;

/// <summary>Shorthand for the files of the bosses.</summary>
internal static class BossParts
{
    /// <summary>The steady ache that keeps healers honest: a small instant hit on everybody.</summary>
    public static BossAbility Pulse(string id, string name, School school, float damage, float first, float every) =>
        new(new(id, name, school), first, every) { OnFinish = [new HitRaid(name, school, damage) { Steady = true }] };

    /// <summary>For bosses that are balanced for five. For more raiders these are only first guesses.</summary>
    public static SizeTuning[] TunedForFive(float health, float mechanics, float attrition, float tank) => Sized(health, mechanics * Unforgiving, attrition, tank);

    /// <summary>What mistakes cost on all of them. Turn this one to make every boss need its leader more, or less.</summary>
    private const float Unforgiving = 1.1f;

    private static SizeTuning[] Sized(float health, float mechanics, float attrition, float tank) =>
    [
        new(health, mechanics, attrition, tank), new(health * 2.1f, mechanics, attrition * 1.2f, tank * 1.1f),
        new(health * 4.5f, mechanics, attrition * 1.2f, tank * 1.2f), new(health * 8.5f, mechanics, attrition * 1.2f, tank * 1.3f),
    ];
}
